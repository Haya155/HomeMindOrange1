using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class EquipmentController : CompanyControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;
    public EquipmentController(ApplicationDbContext db, IWebHostEnvironment environment) : base(db)
    { _db = db; _environment = environment; }

    private Task<int?> GetCompanyId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
    }

    private async Task LoadLists(int companyId)
    {
        var locations = await _db.CompanyLocations.Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).ToListAsync();
        ViewBag.HasLocations = locations.Count > 0;
        ViewBag.Locations = new SelectList(locations, "CompanyLocationId", "Name");
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "CategoryId", "Name");
        ViewBag.Manufacturers = new SelectList(await _db.Manufacturers.OrderBy(m => m.Name).ToListAsync(), "ManufacturerId", "Name");
    }

    [HttpGet("company-add-equipment")]
    public async Task<IActionResult> AddEquipment(int? locationId)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        await LoadLists(companyId.Value);
        var locations = await _db.CompanyLocations.AsNoTracking()
            .Where(l => l.CompanyId == companyId.Value)
            .OrderBy(l => l.CompanyLocationId).ToListAsync();
        var selected = locations.FirstOrDefault(l => l.CompanyLocationId == locationId)
            ?? locations.FirstOrDefault(l => l.Name == "Main Branch")
            ?? locations.FirstOrDefault();
        return View(new CompanyEquipmentForm { CompanyLocationId = selected?.CompanyLocationId });
    }

    [HttpPost("company-add-equipment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddEquipment(CompanyEquipmentForm form)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var device = new Device { CompanyId = companyId.Value };
        return await SaveEquipment(form, device, companyId.Value, false);
    }

    [HttpGet("company-equipment/edit/{id:int}")]
    public async Task<IActionResult> EditEquipment(int id)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var d = await _db.Devices.AsNoTracking().FirstOrDefaultAsync(x => x.DeviceId == id && x.CompanyId == companyId);
        if (d == null) return NotFound();
        await LoadLists(companyId.Value);
        ViewData["WorkspaceBranchId"] = d.CompanyLocationId;
        return View("AddEquipment", new CompanyEquipmentForm
        {
            DeviceId = d.DeviceId, Name = d.Name, CompanyLocationId = d.CompanyLocationId,
            InternalLocation = d.Location,
            CategoryId = d.CategoryId, ManufacturerId = d.ManufacturerId,
            ModelNumber = d.ModelNumber, SerialNumber = d.SerialNumber,
            PurchaseDate = d.PurchaseDate, PurchasePrice = d.PurchasePrice,
            WarrantyEndDate = d.WarrantyEndDate, WarrantyProvider = d.WarrantyProvider,
            MaintenanceInterval = d.MaintenanceInterval, LastServiceDate = d.LastServiceDate,
            ReminderLead = d.ReminderLead, Notes = d.Notes,
            ExistingImagePath = d.ImagePath, ExistingProofPath = d.PurchaseProofPath
        });
    }

    [HttpPost("company-equipment/edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEquipment(int id, CompanyEquipmentForm form)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceId == id && d.CompanyId == companyId);
        if (device == null) return NotFound();
        form.DeviceId = id;
        return await SaveEquipment(form, device, companyId.Value, true);
    }

    private sealed record ChatDraft(Guid Id, int CompanyId, string UserId, DateTime ExpiresAt, CompanyEquipmentForm Equipment);
    public sealed record ChatConfirmInput(string Token, bool Confirmed);

    [HttpGet("company-equipment/chat/options")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ChatOptions()
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        return Json(new {
            branches = await _db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).Select(l => new { id = l.CompanyLocationId, name = l.Name }).ToListAsync(),
            categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { id = c.CategoryId, name = c.Name }).ToListAsync(),
            brands = await _db.Manufacturers.AsNoTracking().OrderBy(m => m.Name).Select(m => new { id = m.ManufacturerId, name = m.Name }).ToListAsync(),
            today = HomeMindOrange1.Services.JordanTime.Today.ToString("yyyy-MM-dd")
        });
    }

    [HttpPost("company-equipment/chat/preview"), ValidateAntiForgeryToken, RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> ChatPreview([FromBody] CompanyEquipmentForm form, [FromServices] IDataProtectionProvider protection)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        if (form == null) return BadRequest();
        // Chat adds only a new asset. Attachments can be added later from its edit page.
        form.DeviceId = 0; form.DeviceImage = null; form.PurchaseProof = null;
        form.ExistingImagePath = null; form.ExistingProofPath = null; form.RemoveImage = false; form.RemoveProof = false;
        var branch = await ValidateEquipmentAsync(form, new Device { CompanyId = companyId.Value }, companyId.Value, false);
        if (!ModelState.IsValid || branch == null) return ChatErrors();
        var expiresAt = DateTime.UtcNow.AddMinutes(15);
        var draft = new ChatDraft(Guid.NewGuid(), companyId.Value, User.FindFirstValue(ClaimTypes.NameIdentifier)!, expiresAt, form);
        var token = protection.CreateProtector("HOMEmind.CompanyEquipment.Chat.v1").Protect(JsonSerializer.Serialize(draft));
        return Json(new { token, expiresAt, summary = new {
            form.Name, Branch = branch.Name,
            Category = await _db.Categories.Where(c => c.CategoryId == form.CategoryId).Select(c => c.Name).SingleAsync(),
            Brand = await _db.Manufacturers.Where(m => m.ManufacturerId == form.ManufacturerId).Select(m => m.Name).SingleAsync(),
            form.InternalLocation, form.ModelNumber, form.SerialNumber, form.PurchaseDate, form.PurchasePrice, form.WarrantyEndDate, form.Notes
        } });
    }

    [HttpPost("company-equipment/chat/confirm"), ValidateAntiForgeryToken, RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> ChatConfirm([FromBody] ChatConfirmInput input, [FromServices] IDataProtectionProvider protection)
    {
        if (input == null || !input.Confirmed || string.IsNullOrWhiteSpace(input.Token) || input.Token.Length > 32768) return BadRequest();
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        ChatDraft? draft;
        try { draft = JsonSerializer.Deserialize<ChatDraft>(protection.CreateProtector("HOMEmind.CompanyEquipment.Chat.v1").Unprotect(input.Token)); }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException or FormatException)
        { return BadRequest(new { code = "invalid_draft", error = "The device preview is invalid. Start again." }); }
        if (draft == null || draft.Equipment == null || draft.Id == Guid.Empty)
            return BadRequest(new { code = "invalid_draft", error = "The device preview is invalid. Start again." });
        if (draft.CompanyId != companyId.Value || draft.UserId != User.FindFirstValue(ClaimTypes.NameIdentifier)) return Forbid();
        if (draft.ExpiresAt <= DateTime.UtcNow)
            return await ChatReplayAsync(draft.Id, companyId.Value) ?? Conflict(new { code = "expired", error = "The device preview expired. Start again." });
        TryValidateModel(draft.Equipment);
        return await SaveEquipment(draft.Equipment, new Device { CompanyId = companyId.Value }, companyId.Value, false, draft.Id);
    }

    private async Task<IActionResult?> ChatReplayAsync(Guid draftId, int companyId)
    {
        var marker = draftId.ToString("N");
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var previous = await _db.AuditLogs.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == uid && a.Action == "CompanyChatDeviceAdded" && a.EntityType == "CompanyChatDraft" && a.EntityId == marker);
        if (previous == null) return null;
        using var saved = JsonDocument.Parse(previous.NewValues!);
        var id = saved.RootElement.GetProperty("DeviceId").GetInt32();
        var existing = await _db.Devices.AsNoTracking().SingleOrDefaultAsync(d => d.DeviceId == id && d.CompanyId == companyId);
        return existing == null ? Conflict(new { code = "already_processed", error = "This confirmation was already used. Check company equipment." }) : ChatSaved(existing, true);
    }

    private IActionResult ChatSaved(Device device, bool repeated) => Json(new {
        device.DeviceId, device.Name, device.CompanyLocationId, repeated,
        url = Url.Content("~/company-equipment/details/" + device.DeviceId),
        editUrl = Url.Content("~/company-equipment/edit/" + device.DeviceId)
    });

    private IActionResult ChatErrors() => BadRequest(new { code = "validation", errors = ModelState
        .Where(x => x.Value != null && x.Value.Errors.Count > 0).ToDictionary(x => x.Key, x => x.Value!.Errors
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).Distinct().ToArray()) });

    private async Task<CompanyLocation?> ValidateEquipmentAsync(CompanyEquipmentForm form, Device device, int companyId, bool editing)
    {
        var location = await _db.CompanyLocations.FirstOrDefaultAsync(l => l.CompanyLocationId == form.CompanyLocationId && l.CompanyId == companyId);
        if (location == null) ModelState.AddModelError(nameof(form.CompanyLocationId), "Choose a valid company location.");
        if (!await _db.Categories.AnyAsync(c => c.CategoryId == form.CategoryId)) ModelState.AddModelError(nameof(form.CategoryId), "Choose a valid category.");
        if (!await _db.Manufacturers.AnyAsync(m => m.ManufacturerId == form.ManufacturerId)) ModelState.AddModelError(nameof(form.ManufacturerId), "Choose a valid manufacturer.");
        if (form.PurchaseDate?.Date > HomeMindOrange1.Services.JordanTime.Today) ModelState.AddModelError(nameof(form.PurchaseDate), "Purchase date cannot be in the future.");
        if (form.LastServiceDate?.Date > HomeMindOrange1.Services.JordanTime.Today) ModelState.AddModelError(nameof(form.LastServiceDate), "Last service date cannot be in the future.");
        if (form.WarrantyEndDate < form.PurchaseDate) ModelState.AddModelError(nameof(form.WarrantyEndDate), "Warranty end cannot be before purchase date.");
        if (editing && device.CompanyLocationId != form.CompanyLocationId && await _db.ServiceRequests.AnyAsync(r => r.DeviceId == device.DeviceId))
            ModelState.AddModelError(nameof(form.CompanyLocationId), "Devices with service history cannot change branches because reports use the current branch.");
        ValidateUpload(form.DeviceImage, false, nameof(form.DeviceImage));
        ValidateUpload(form.PurchaseProof, true, nameof(form.PurchaseProof));
        form.ExistingImagePath = device.ImagePath;
        form.ExistingProofPath = device.PurchaseProofPath;
        return location;
    }

    private async Task<IActionResult> SaveEquipment(CompanyEquipmentForm form, Device device, int companyId, bool editing, Guid? chatDraftId = null)
    {
        // Chat serializes replays on the company row below; other companies' audit reads
        // need no serializable range locks. The ordinary form keeps its previous isolation.
        await using var transaction = await _db.Database.BeginTransactionAsync(chatDraftId.HasValue
            ? System.Data.IsolationLevel.ReadCommitted : System.Data.IsolationLevel.Serializable);
        if (chatDraftId.HasValue)
        {
            // One SQL lock covers replay checks and the new device/audit record commit.
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT CompanyId FROM dbo.Companies WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {companyId}");
            var previous = await ChatReplayAsync(chatDraftId.Value, companyId);
            if (previous != null) return previous;
        }
        if (editing)
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT DeviceId FROM dbo.Devices WITH (UPDLOCK, HOLDLOCK) WHERE DeviceId = {device.DeviceId}");
            await _db.Entry(device).ReloadAsync();
            if (_db.Entry(device).State == EntityState.Detached || device.CompanyId != companyId) return NotFound();
        }
        var location = await ValidateEquipmentAsync(form, device, companyId, editing);
        if (!ModelState.IsValid || location == null)
        {
            if (chatDraftId.HasValue) return ChatErrors();
            await LoadLists(companyId);
            return View("AddEquipment", form);
        }
        string? image = null, proof = null;
        try
        {
            image = await SaveFile(form.DeviceImage, false);
            proof = await SaveFile(form.PurchaseProof, true);
        }
        catch (InvalidDataException)
        {
            DeleteFile(image); DeleteFile(proof);
            ModelState.AddModelError("", "Invalid uploaded file.");
            await LoadLists(companyId);
            return View("AddEquipment", form);
        }
        catch { DeleteFile(image); DeleteFile(proof); throw; }
        var oldImage = device.ImagePath;
        var oldProof = device.PurchaseProofPath;
        device.Name = form.Name.Trim();
        device.CompanyLocationId = location.CompanyLocationId;
        device.Location = string.IsNullOrWhiteSpace(form.InternalLocation) ? null : form.InternalLocation.Trim();
        device.CategoryId = form.CategoryId!.Value;
        device.ManufacturerId = form.ManufacturerId!.Value;
        device.ModelNumber = form.ModelNumber;
        device.SerialNumber = form.SerialNumber;
        device.PurchaseDate = form.PurchaseDate;
        device.WarrantyEndDate = form.WarrantyEndDate;
        device.PurchasePrice = form.PurchasePrice;
        device.WarrantyProvider = form.WarrantyProvider;
        device.MaintenanceInterval = form.MaintenanceInterval;
        device.LastServiceDate = form.LastServiceDate;
        device.ReminderLead = form.ReminderLead;
        device.Notes = form.Notes;
        device.ImagePath = image ?? (form.RemoveImage ? null : oldImage);
        device.PurchaseProofPath = proof ?? (form.RemoveProof ? null : oldProof);
        if (!editing) _db.Devices.Add(device);
        try
        {
            await _db.SaveChangesAsync();
            if (chatDraftId.HasValue)
            {
                _db.AuditLogs.Add(new AuditLog { UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                    Action = "CompanyChatDeviceAdded", EntityType = "CompanyChatDraft", EntityId = chatDraftId.Value.ToString("N"),
                    Description = "Company equipment added after chat confirmation.",
                    NewValues = JsonSerializer.Serialize(new { device.DeviceId, CompanyId = companyId }), CreatedAt = DateTime.UtcNow, IsSuccessful = true });
                await _db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
        }
        catch { DeleteFile(image); DeleteFile(proof); throw; }
        if (image != null || form.RemoveImage) DeleteFile(oldImage);
        if (proof != null || form.RemoveProof) DeleteFile(oldProof);
        if (chatDraftId.HasValue) return ChatSaved(device, false);
        TempData["Success"] = editing ? "Device updated successfully." : "Device added successfully.";
        return RedirectToAction(nameof(Equipment), new { locationId = device.CompanyLocationId });
    }

    [HttpPost("company-equipment/delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEquipment(int id)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceId == id && d.CompanyId == companyId);
        if (device == null) return NotFound();
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT DeviceId FROM dbo.Devices WITH (UPDLOCK, HOLDLOCK) WHERE DeviceId = {id}");
        await _db.Entry(device).ReloadAsync();
        if (_db.Entry(device).State == EntityState.Detached || device.CompanyId != companyId) return NotFound();
        if (await _db.ServiceRequests.AnyAsync(r => r.DeviceId == id))
        {
            TempData["Error"] = "This device has service history and cannot be deleted.";
            return RedirectToAction(nameof(Equipment), new { locationId = device.CompanyLocationId });
        }
        _db.Devices.Remove(device);
        try { await _db.SaveChangesAsync(); await transaction.CommitAsync(); }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Device could not be deleted because it has related records.";
            return RedirectToAction(nameof(Equipment), new { locationId = device.CompanyLocationId });
        }
        DeleteFile(device.ImagePath); DeleteFile(device.PurchaseProofPath);
        TempData["Success"] = "Device deleted.";
        return RedirectToAction(nameof(Equipment), new { locationId = device.CompanyLocationId });
    }

    [HttpGet("company-equipment")]
    public async Task<IActionResult> Equipment(int? locationId, string? search, string? warranty, int pageNumber = 1)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var query = _db.Devices.AsNoTracking().Where(d => d.CompanyId == companyId && (!locationId.HasValue || d.CompanyLocationId == locationId));
        if (!string.IsNullOrWhiteSpace(search)) { var term = search.Trim(); query = query.Where(d => d.Name.Contains(term) || (d.SerialNumber != null && d.SerialNumber.Contains(term)) || (d.ModelNumber != null && d.ModelNumber.Contains(term)) || d.Manufacturer.Name.Contains(term)); }
        var today = HomeMindOrange1.Services.JordanTime.Today;
        if (warranty == "active") query = query.Where(d => d.WarrantyEndDate >= today);
        else if (warranty == "expired") query = query.Where(d => d.WarrantyEndDate < today);
        else if (warranty == "unknown") query = query.Where(d => d.WarrantyEndDate == null);
        var pageQuery = await CompanyPaging.Apply(query.OrderBy(d => d.Name).ThenBy(d => d.DeviceId), ViewData, pageNumber);
        var devices = await pageQuery.Include(d => d.Category).Include(d => d.Manufacturer).Include(d => d.CompanyLocation)
            .Include(d => d.ServiceRequests).AsSplitQuery().ToListAsync();
        ViewBag.Search = search; ViewBag.Warranty = warranty;
        ViewBag.BranchOptions = await _db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).ToListAsync();
        ViewBag.SelectedBranch = locationId;
        return View(devices);
    }
    [HttpGet("company-equipment/details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var device = await _db.Devices.AsNoTracking().Include(d => d.Category).Include(d => d.Manufacturer).Include(d => d.CompanyLocation)
            .Include(d => d.ServiceRequests).ThenInclude(r => r.Payment).AsSplitQuery()
            .FirstOrDefaultAsync(d => d.DeviceId == id && d.CompanyId == companyId);
        if (device == null) return NotFound();
        ViewData["WorkspaceBranchId"] = device.CompanyLocationId;
        return View(device);
    }

        private void ValidateUpload(IFormFile? file, bool proof, string key)
        {
            if (file == null || file.Length == 0) return;
            if (file.Length > 5 * 1024 * 1024) { ModelState.AddModelError(key, "Maximum file size is 5 MB."); return; }
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!(new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(ext) || (proof && ext == ".pdf")))
                ModelState.AddModelError(key, "Unsupported file type.");
        }

        private async Task<string?> SaveFile(IFormFile? file, bool proof)
        {
            if (file == null || file.Length == 0) return null;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            // Verify signature for supported images and PDFs; do not trust extension alone.
            var header = new byte[12];
            await using (var input = file.OpenReadStream()) await input.ReadExactlyAsync(header.AsMemory(0, (int)Math.Min(file.Length, 12)));
            bool valid = ext switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
                ".png" => header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                ".webp" => header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
                ".pdf" => proof && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
                _ => false
            };
            if (!valid) throw new InvalidDataException("Invalid uploaded file.");
            var root = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var folder = Path.Combine(root, "uploads", "devices"); Directory.CreateDirectory(folder);
            var name = $"{Guid.NewGuid():N}{ext}";
            await using var target = System.IO.File.Create(Path.Combine(folder, name));
            await file.CopyToAsync(target);
            return $"/uploads/devices/{name}";
        }

        private void DeleteFile(string? path)
        {
            if (path == null || !path.StartsWith("/uploads/devices/", StringComparison.Ordinal)) return;
            var name = Path.GetFileName(path);
            if (name != path["/uploads/devices/".Length..] || string.IsNullOrWhiteSpace(name)) return;
            var root = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var full = Path.Combine(root, "uploads", "devices", name);
            if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
        }
}
