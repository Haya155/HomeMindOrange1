
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Services;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class DevicesController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly NotificationService _notificationService;
        public DevicesController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, IWebHostEnvironment environment, NotificationService notificationService)
        {
            _userManager = userManager;
            _context = context;
            _environment = environment;
            _notificationService = notificationService;
        }

        [HttpGet("my-devices")]
        public async Task<IActionResult> MyDevices(string? q, string? warranty, int pageNumber = 1)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var all = _context.Devices.AsNoTracking().Where(d => d.UserId == userId && d.CompanyId == null);
            var today = JordanTime.Today;
            var soon = today.AddDays(30);
            ViewBag.Total = await all.CountAsync();
            ViewBag.Active = await all.CountAsync(d => d.WarrantyEndDate > soon);
            ViewBag.Expired = await all.CountAsync(d => d.WarrantyEndDate < today);
            ViewBag.Soon = await all.CountAsync(d => d.WarrantyEndDate >= today && d.WarrantyEndDate <= soon);
            ViewBag.Unknown = await all.CountAsync(d => d.WarrantyEndDate == null);
            ViewBag.Maintenance = await all.CountAsync(d => d.ServiceRequests.Any(r => r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || r.RequestStatus == "WaitingApproval"));
            ViewBag.Query = q;
            ViewBag.Warranty = warranty;
            var filtered = all;
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                filtered = filtered.Where(d => d.Name.Contains(term) || (d.Location != null && d.Location.Contains(term)) || d.Manufacturer.Name.Contains(term));
            }
            if (warranty == "active") filtered = filtered.Where(d => d.WarrantyEndDate > soon);
            if (warranty == "expired") filtered = filtered.Where(d => d.WarrantyEndDate < today);
            if (warranty == "soon") filtered = filtered.Where(d => d.WarrantyEndDate >= today && d.WarrantyEndDate <= soon);
            if (warranty == "unknown") filtered = filtered.Where(d => d.WarrantyEndDate == null);
            var paged = await IndividualPaging.Apply(filtered.OrderBy(d => d.Location).ThenBy(d => d.Name).ThenBy(d => d.DeviceId), ViewData, pageNumber);
            return View("~/Areas/Individual/Views/Devices/MyDevices.cshtml", await paged.Include(d => d.Category).Include(d => d.Manufacturer).Include(d => d.ServiceRequests).ToListAsync());
        }

        private async Task PopulateLists()
        {
            ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), "CategoryId", "Name");
            ViewBag.Manufacturers = new SelectList(await _context.Manufacturers.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), "ManufacturerId", "Name");
        }

        [HttpGet("add-device")]
        public async Task<IActionResult> AddDevice()
        {
            await PopulateLists();
            return View("~/Areas/Individual/Views/Devices/AddDevice.cshtml", new DeviceFormViewModel());
        }

        [HttpPost("add-device"), ValidateAntiForgeryToken, RequestSizeLimit(12 * 1024 * 1024)]
        public async Task<IActionResult> AddDevice(DeviceFormViewModel form)
        {
            await ValidateForm(form);
            var mindo = Request.Headers["X-Mindo"] == "1";
            if (mindo && !ModelState.IsValid) return BadRequest(ModelState);
            if (!ModelState.IsValid) { await PopulateLists(); return View("~/Areas/Individual/Views/Devices/AddDevice.cshtml", form); }
            var device = new Device { UserId = _userManager.GetUserId(User) };
            Map(form, device);
            var files = new List<string>();
            try
            {
                device.ImagePath = await SaveFile(form.DeviceImage, false);
                if (device.ImagePath != null) files.Add(device.ImagePath);
                device.PurchaseProofPath = await SaveFile(form.PurchaseProof, true);
                if (device.PurchaseProofPath != null) files.Add(device.PurchaseProofPath);
                _context.Devices.Add(device);
                await _context.SaveChangesAsync();
            }
            catch (InvalidDataException) { foreach (var file in files) DeleteFile(file); if (mindo) return BadRequest(new { error = "Invalid uploaded file." }); throw; }
            catch { foreach (var file in files) DeleteFile(file); throw; }
            await _notificationService.CreateAsync(
            device.UserId!,
            "Device Added Successfully",
            $"Your {device.Name} has been added to your devices.",
            "/my-devices"
        );

            if (mindo) return Json(new { device.DeviceId, device.Name });
            TempData["Success"] = "Device added successfully.";

            return RedirectToAction(nameof(MyDevices));
            
        }

        [HttpGet("edit-device/{id:int}")]
        public async Task<IActionResult> EditDevice(int id)
        {
            var device = await OwnDevice(id);
            if (device == null) return NotFound();
            var form = new DeviceFormViewModel
            {
                DeviceId = id,
                Name = device.Name,
                CategoryId = device.CategoryId,
                ManufacturerId = device.ManufacturerId,
                ModelNumber = device.ModelNumber,
                SerialNumber = device.SerialNumber,
                Location = device.Location ?? "",
                PurchaseDate = device.PurchaseDate,
                WarrantyEndDate = device.WarrantyEndDate,
                PurchasePrice = device.PurchasePrice,
                WarrantyProvider = device.WarrantyProvider,
                MaintenanceInterval = device.MaintenanceInterval,
                LastServiceDate = device.LastServiceDate,
                ReminderLead = device.ReminderLead,
                Notes = device.Notes,
                ExistingImagePath = device.ImagePath,
                ExistingProofPath = device.PurchaseProofPath
            };
            await PopulateLists();
            return View("~/Areas/Individual/Views/Devices/EditDevice.cshtml", form);
        }

        [HttpPost("edit-device/{id:int}"), ValidateAntiForgeryToken, RequestSizeLimit(12 * 1024 * 1024)]
        public async Task<IActionResult> EditDevice(int id, DeviceFormViewModel form)
        {
            var device = await OwnDevice(id);
            if (device == null) return NotFound();
            await ValidateForm(form);
            if (!ModelState.IsValid) { await PopulateLists(); return View("~/Areas/Individual/Views/Devices/EditDevice.cshtml", form); }
            var oldImage = device.ImagePath;
            var oldProof = device.PurchaseProofPath;
            var newFiles = new List<string>();
            try
            {
                var image = await SaveFile(form.DeviceImage, false);
                var proof = await SaveFile(form.PurchaseProof, true);
                if (image != null) newFiles.Add(image);
                if (proof != null) newFiles.Add(proof);
                Map(form, device);
                if (image != null || form.RemoveImage) device.ImagePath = image;
                if (proof != null || form.RemoveProof) device.PurchaseProofPath = proof;
                await _context.SaveChangesAsync();
            }
            catch { foreach (var file in newFiles) DeleteFile(file); throw; }
            if (oldImage != device.ImagePath) DeleteFile(oldImage);
            if (oldProof != device.PurchaseProofPath) DeleteFile(oldProof);
            TempData["Success"] = "Device updated successfully.";
            return RedirectToAction(nameof(MyDevices));
        }

        [HttpGet("device-details/{id:int}")]
        public async Task<IActionResult> DeviceDetails(int id)
        {
            var device = await _context.Devices.AsNoTracking().Include(d => d.Category)
                .Include(d => d.Manufacturer).Include(d => d.ServiceRequests)
                .FirstOrDefaultAsync(d => d.DeviceId == id && d.UserId == _userManager.GetUserId(User));
            if (device == null) return NotFound();
            return View("~/Areas/Individual/Views/Devices/DeviceDetails.cshtml", device);
        }

        [HttpPost("delete-device/{id:int}"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDevice(int id)
        {
            var device = await OwnDevice(id);
            if (device == null) return NotFound();
            if (await _context.ServiceRequests.AnyAsync(r => r.DeviceId == id))
            {
                TempData["Error"] = "This device has service history and cannot be deleted.";
                return RedirectToAction(nameof(MyDevices));
            }
            _context.Devices.Remove(device);
            await _context.SaveChangesAsync();
            DeleteFile(device.ImagePath); DeleteFile(device.PurchaseProofPath);
            TempData["Success"] = "Device deleted.";
            return RedirectToAction(nameof(MyDevices));
        }

        private Task<Device?> OwnDevice(int id) => _context.Devices.FirstOrDefaultAsync(d => d.DeviceId == id && d.UserId == _userManager.GetUserId(User));

        private async Task ValidateForm(DeviceFormViewModel form)
        {
            DeviceFormRules.Validate(form, ModelState);
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == form.CategoryId)) ModelState.AddModelError(nameof(form.CategoryId), "Choose a valid category.");
            if (!await _context.Manufacturers.AnyAsync(m => m.ManufacturerId == form.ManufacturerId)) ModelState.AddModelError(nameof(form.ManufacturerId), "Choose a valid manufacturer.");
            if (form.PurchaseDate > HomeMindOrange1.Services.JordanTime.Today) ModelState.AddModelError(nameof(form.PurchaseDate), "Purchase date cannot be in the future.");
            if (form.PurchaseDate.HasValue && form.WarrantyEndDate.HasValue && form.WarrantyEndDate < form.PurchaseDate)
                ModelState.AddModelError(nameof(form.WarrantyEndDate), "Warranty expiry must be after purchase date.");
            ValidateUpload(form.DeviceImage, false, nameof(form.DeviceImage));
            ValidateUpload(form.PurchaseProof, true, nameof(form.PurchaseProof));
        }

        private void ValidateUpload(IFormFile? file, bool proof, string key)
        {
            if (file == null || file.Length == 0) return;
            if (file.Length > 5 * 1024 * 1024) { ModelState.AddModelError(key, "Maximum file size is 5 MB."); return; }
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!(new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(ext) || (proof && ext == ".pdf")))
                ModelState.AddModelError(key, "Unsupported file type.");
        }

        private static void Map(DeviceFormViewModel f, Device d)
        {
            d.Name = f.Name.Trim(); d.CategoryId = f.CategoryId; d.ManufacturerId = f.ManufacturerId;
            d.ModelNumber = f.ModelNumber?.Trim(); d.SerialNumber = f.SerialNumber?.Trim();
            d.Location = f.Location.Trim(); d.PurchaseDate = f.PurchaseDate; d.WarrantyEndDate = f.WarrantyEndDate;
            d.PurchasePrice = f.PurchasePrice; d.WarrantyProvider = f.WarrantyProvider?.Trim();
            d.MaintenanceInterval = f.MaintenanceInterval; d.LastServiceDate = f.LastServiceDate;
            d.ReminderLead = f.ReminderLead; d.Notes = f.Notes?.Trim();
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
}
