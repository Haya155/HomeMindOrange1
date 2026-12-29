using HomeMindOrange1.Services;

using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class LiveDispatchController : CompanyControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public LiveDispatchController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, IWebHostEnvironment environment) : base(context)
        {
            _userManager = userManager;
            _context = context;
            _environment = environment;
        }

        [HttpPost("company-live-dispatch/cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, int? locationId)
        {
            var userId = _userManager.GetUserId(User);
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var changed = await _context.ServiceRequests.Where(r => r.ServiceRequestId == id &&
                r.UserId == userId && r.Device.Company != null && r.Device.Company.UserId == userId &&
                r.RequestStatus == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, "Cancelled"));
            if (changed == 0) return Conflict("Only your pending requests can be cancelled.");
            _context.RequestStatusHistories.Add(new RequestStatusHistory
            {
                ServiceRequestId = id, Status = "Cancelled", Notes = "Cancelled by customer.", ChangedAt = DateTime.UtcNow
            });
            var provider = await _context.ServiceRequests.Where(r => r.ServiceRequestId == id)
                .Select(r => new { UserId = r.ServiceCenter != null ? r.ServiceCenter.UserId : r.Technician != null ? r.Technician.UserId : null, r.ServiceCenterId }).SingleAsync();
            if (!string.IsNullOrEmpty(provider.UserId))
                _context.Notifications.Add(new Notification { UserId = provider.UserId, Title = "Request cancelled", Message = "The customer cancelled the service request.", TargetUrl = provider.ServiceCenterId.HasValue ? "/service-center-requests" : "/technician-requests" });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction("Requests", "Requests", new { locationId });
        }

        private async Task LoadLiveDispatchLists(int? locationId = null)
        {
            var userId = _userManager.GetUserId(User);
            ViewBag.MyServiceDevices = await _context.Devices.AsNoTracking()
                .Include(d => d.Manufacturer).Include(d => d.Category).Include(d => d.CompanyLocation)
                .Where(d => d.Company != null && d.Company.UserId == userId && (!locationId.HasValue || d.CompanyLocationId == locationId)).OrderBy(d => d.Name).ToListAsync();
            var now = DateTime.UtcNow;
            ViewBag.LiveTechnicians = await _context.Technicians.AsNoTracking()
                .Include(t => t.User).Include(t => t.Categories)
                .Where(t => t.TechnicianType == "Independent" && t.IsAvailable && t.IsApproved && !t.IsRejected && t.User != null && (!t.User.LockoutEnabled || t.User.LockoutEnd == null || t.User.LockoutEnd <= now)
                    && _context.ProviderSubscriptions.Any(s => s.TechnicianId == t.TechnicianId && s.IsActive && s.Plan.IsActive &&
                        (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))))
                .ToListAsync();
            ViewBag.TechnicianRatings = await _context.Reviews.AsNoTracking()
                .Where(r => r.ServiceRequest.TechnicianId != null && r.ServiceRequest.Payment != null && r.ServiceRequest.Payment.PaymentStatus == "Paid")
                .GroupBy(r => r.ServiceRequest.TechnicianId!.Value)
                .Select(g => new { Id = g.Key, Rating = g.Average(r => r.Rating) })
                .ToDictionaryAsync(g => g.Id, g => g.Rating);
            ViewBag.LiveCenters = await _context.ServiceCenters.AsNoTracking()
                .Include(c => c.Brands)
                .Where(c => c.IsApproved && !c.IsRejected && (!c.User.LockoutEnabled || c.User.LockoutEnd == null || c.User.LockoutEnd <= now) && _context.ProviderSubscriptions.Any(s => s.ServiceCenterId == c.ServiceCenterId && s.IsActive && s.Plan.IsActive &&
                    (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))))
                .ToListAsync();
        }

        [HttpGet("company-live-dispatch")]
        public async Task<IActionResult> LiveDispatch(int? deviceId, int? conversationId, int? rejectedRequestId, int? technicianId, int? locationId, int? serviceCenterId)
        {
            await LoadLiveDispatchLists(locationId);
            var form = new ServiceRequestFormViewModel();
            if (technicianId.HasValue && ((List<HomeMindOrange1.Models.Technician>)ViewBag.LiveTechnicians).Any(t => t.TechnicianId == technicianId.Value))
                form.TechnicianId = technicianId.Value;
            if (serviceCenterId.HasValue && ((List<HomeMindOrange1.Models.ServiceCenter>)ViewBag.LiveCenters).Any(c => c.ServiceCenterId == serviceCenterId.Value))
                form.ServiceCenterId = serviceCenterId.Value;
            if (deviceId.HasValue)
            {
                if (!await _context.Devices.AnyAsync(d => d.DeviceId == deviceId && d.Company != null && d.Company.UserId == _userManager.GetUserId(User) && (!locationId.HasValue || d.CompanyLocationId == locationId))) return NotFound();
                form.DeviceId = deviceId.Value;
            }
            var userId = _userManager.GetUserId(User);
            if (rejectedRequestId.HasValue)
            {
                var rejected = await _context.ServiceRequests.AsNoTracking().FirstOrDefaultAsync(r => r.ServiceRequestId == rejectedRequestId && r.UserId == userId && r.Device.Company != null && r.Device.Company.UserId == userId && (!locationId.HasValue || r.Device.CompanyLocationId == locationId) && r.RequestStatus == "Escalated" && r.WarrantyClaim != null && r.WarrantyClaim.Status == "Rejected");
                if (rejected == null) return NotFound();
                form.RejectedRequestId = rejected.ServiceRequestId;
                form.DeviceId = rejected.DeviceId;
                form.Problem = rejected.ProblemDescription;
                form.ServiceType = rejected.ServiceType;
                ViewBag.RejectedDeviceId = rejected.DeviceId;
            }
            if (!rejectedRequestId.HasValue && conversationId.HasValue && deviceId.HasValue)
            {
                var marker = "DeviceId:" + deviceId.Value;
                var chat = await _context.AIConversations.Include(c => c.Messages).FirstOrDefaultAsync(c => c.AIConversationId == conversationId && c.UserId == userId && c.Messages.Any(m => m.Sender == "System" && m.Content == marker));
                if (chat != null) {
                    form.ConversationId = chat.AIConversationId;
                    var latest = chat.Messages.Where(m => m.Sender == "User" || m.Sender == "AI").OrderBy(m => m.AIMessageId).LastOrDefault()?.AIMessageId ?? 0;
                    var valid = chat.Messages.Any(m => m.Sender == "System" && m.Content == "TechnicalSummaryGroundedV4:" + latest);
                    form.Problem = valid && TempData.Peek("SummaryError") == null ? chat.Summary ?? "" : "";
                }
            }
            var selectedDevice = ((List<Device>)ViewBag.MyServiceDevices).FirstOrDefault(d => d.DeviceId == form.DeviceId);
            if (selectedDevice?.CompanyLocation != null)
                {
                var address = string.Join(", ", new[] { selectedDevice.CompanyLocation.City, selectedDevice.CompanyLocation.Address }.Where(x => !string.IsNullOrWhiteSpace(x)));
                form.Location = address[..Math.Min(250, address.Length)];
            }
            return View(form);
        }

        [HttpPost("company-live-dispatch")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> LiveDispatch(ServiceRequestFormViewModel form, int? locationId)
        {
            var userId = _userManager.GetUserId(User);
            var device = await _context.Devices.FirstOrDefaultAsync(d => d.DeviceId == form.DeviceId && d.Company != null && d.Company.UserId == userId && (!locationId.HasValue || d.CompanyLocationId == locationId));
            if (form.ConversationId.HasValue)
            {
                var marker = "DeviceId:" + form.DeviceId;
                if (!await _context.AIConversations.AnyAsync(c => c.AIConversationId == form.ConversationId && c.UserId == userId && c.Messages.Any(m => m.Sender == "System" && m.Content == marker)))
                    ModelState.AddModelError("ConversationId", "Invalid AI conversation.");
            }
            if (device == null) ModelState.AddModelError("DeviceId", "Choose one of your devices.");
            if (form.ServiceType != "Repair" && form.ServiceType != "Maintenance")
                ModelState.AddModelError("ServiceType", "Choose a valid service type.");
            if (form.PreferredDate == null || form.PreferredDate.Value.Date < JordanTime.Today)
                ModelState.AddModelError("PreferredDate", "Choose today or a future date.");
            var times = new[] { "10:00 AM – 12:00 PM", "12:00 PM – 02:00 PM", "02:00 PM – 04:00 PM", "04:00 PM – 06:00 PM", "06:00 PM – 08:00 PM" };
            var slotIndex = Array.IndexOf(times, form.PreferredTime);
            if (slotIndex < 0) ModelState.AddModelError("PreferredTime", "Choose a valid time.");
            else if (form.PreferredDate.HasValue && JordanTime.SlotEnded(form.PreferredDate.Value, slotIndex))
                ModelState.AddModelError("PreferredTime", "This time slot has already ended.");
            if (form.ServicePhoto != null && (form.ServicePhoto.Length > 5 * 1024 * 1024 ||
                !new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(Path.GetExtension(form.ServicePhoto.FileName).ToLowerInvariant())))
                ModelState.AddModelError("ServicePhoto", "Upload a JPG, PNG or WebP image up to 5 MB.");
            bool underWarranty = device != null && device.WarrantyEndDate.HasValue && device.WarrantyEndDate.Value.Date >= JordanTime.Today;
            if (form.RejectedRequestId.HasValue)
            {
                var rejected = await _context.ServiceRequests.AsNoTracking().FirstOrDefaultAsync(r => r.ServiceRequestId == form.RejectedRequestId && r.UserId == userId && r.Device.Company != null && r.Device.Company.UserId == userId && (!locationId.HasValue || r.Device.CompanyLocationId == locationId) && r.RequestStatus == "Escalated" && r.WarrantyClaim != null && r.WarrantyClaim.Status == "Rejected");
                if (rejected == null || rejected.DeviceId != form.DeviceId) return BadRequest("Invalid rejected warranty request.");
                ViewBag.RejectedDeviceId = rejected.DeviceId;
                underWarranty = false;
            }
            var now = DateTime.UtcNow;
            if (device != null && underWarranty)
            {
                bool validCenter = form.ServiceCenterId.HasValue && await _context.ServiceCenters.AnyAsync(c =>
                    c.IsApproved && !c.IsRejected && (!c.User.LockoutEnabled || c.User.LockoutEnd == null || c.User.LockoutEnd <= now) && c.ServiceCenterId == form.ServiceCenterId && c.Brands.Any(b => b.ManufacturerId == device.ManufacturerId) &&
                    _context.ProviderSubscriptions.Any(s => s.ServiceCenterId == c.ServiceCenterId && s.IsActive && s.Plan.IsActive &&
                        (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))));
                if (!validCenter) ModelState.AddModelError("ServiceCenterId", "Choose an authorized service center for this brand.");
            }
            else if (device != null)
            {
                bool validTechnician = form.TechnicianId.HasValue && await _context.Technicians.AnyAsync(t =>
                    t.TechnicianId == form.TechnicianId && t.TechnicianType == "Independent" && t.IsAvailable && t.IsApproved && !t.IsRejected && t.User != null && (!t.User.LockoutEnabled || t.User.LockoutEnd == null || t.User.LockoutEnd <= now) &&
                    t.Categories.Any(c => c.CategoryId == device.CategoryId) &&
                    _context.ProviderSubscriptions.Any(s => s.TechnicianId == t.TechnicianId && s.IsActive && s.Plan.IsActive &&
                        (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))));
                if (!validTechnician) ModelState.AddModelError("TechnicianId", "Choose an available technician for this category.");
            }
            if (form.Latitude.HasValue != form.Longitude.HasValue)
                ModelState.AddModelError("Location", "Choose a complete map location or enter an address only.");
            if (!ModelState.IsValid)
            {
                await LoadLiveDispatchLists(locationId);
                return View(form);
            }
            // Serialize creation for the same device, including simultaneous submissions.
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT DeviceId FROM dbo.Devices WITH (UPDLOCK, HOLDLOCK) WHERE DeviceId = {form.DeviceId}");
            await _context.Entry(device!).ReloadAsync();
            if (_context.Entry(device!).State == EntityState.Detached || !await _context.Devices.AnyAsync(d => d.DeviceId == form.DeviceId && d.Company != null && d.Company.UserId == userId && (!locationId.HasValue || d.CompanyLocationId == locationId)))
                return Conflict("The device or its branch changed. Reload the form.");
            if (!form.RejectedRequestId.HasValue && underWarranty != (device!.WarrantyEndDate.HasValue && device.WarrantyEndDate.Value.Date >= JordanTime.Today))
                return Conflict("Warranty details changed. Reload the form.");
            ServiceRequest? previous = null;
            if (form.RejectedRequestId.HasValue)
            {
                previous = await _context.ServiceRequests.SingleOrDefaultAsync(r => r.ServiceRequestId == form.RejectedRequestId && r.DeviceId == form.DeviceId && r.UserId == userId && r.RequestStatus == "Escalated" && r.WarrantyClaim != null && r.WarrantyClaim.Status == "Rejected");
                if (previous == null) return Conflict("The rejected warranty request is no longer eligible.");
            }
            if (await _context.ServiceRequests.AnyAsync(r => r.DeviceId == form.DeviceId &&
                (r.RequestStatus == "Pending" || r.RequestStatus == "Assigned" ||
                 r.RequestStatus == "InProgress" || (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment") ||
                 (r.RequestStatus == "Escalated" && !(form.RejectedRequestId.HasValue && r.ServiceRequestId == form.RejectedRequestId.Value)))))
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("DeviceId", "This device already has an active service request.");
                await LoadLiveDispatchLists(locationId);
                return View(form);
            }
            string? photoPath = null;
            if (form.ServicePhoto != null && form.ServicePhoto.Length > 0)
            {
                // Validate file content, not only its extension.
                using var stream = new MemoryStream();
                await form.ServicePhoto.CopyToAsync(stream);
                var bytes = stream.ToArray();
                var ext = Path.GetExtension(form.ServicePhoto.FileName).ToLowerInvariant();
                bool jpg = bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
                bool png = bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                bool webp = bytes.Length >= 12 && System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP";
                if (!((jpg && (ext == ".jpg" || ext == ".jpeg")) || (png && ext == ".png") || (webp && ext == ".webp")))
                {
                    ModelState.AddModelError("ServicePhoto", "Invalid image file.");
                    await LoadLiveDispatchLists(locationId);
                    return View(form);
                }
                var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
                var folder = Path.Combine(webRoot, "uploads", "service-requests");
                Directory.CreateDirectory(folder);
                var fileName = Guid.NewGuid().ToString("N") + ext;
                await System.IO.File.WriteAllBytesAsync(Path.Combine(folder, fileName), bytes);
                photoPath = "/uploads/service-requests/" + fileName;
            }
            var request = new ServiceRequest
            {
                DeviceId = form.DeviceId,
                ConversationId = form.ConversationId,
                UserId = userId!,
                ProblemTitle = form.ServiceType,
                ProblemDescription = form.Problem.Trim(),
                ServiceType = form.ServiceType,
                ServiceLocation = form.Location.Trim(),
                Latitude = form.Latitude,
                Longitude = form.Longitude,
                PreferredDate = form.PreferredDate,
                PreferredTime = form.PreferredTime,
                ProblemPhotoPath = photoPath,
                WarrantyStatus = underWarranty ? "UnderWarranty" : "Expired",
                RequestStatus = "Pending",
                TechnicianId = underWarranty ? null : form.TechnicianId,
                ServiceCenterId = underWarranty ? form.ServiceCenterId : null,
                CreatedAt = DateTime.UtcNow
            };
            try
            {
                if (previous != null)
                {
                    previous.RequestStatus = "Rejected";
                    _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = previous.ServiceRequestId, Status = "Rejected", Notes = "Rejected warranty claim replaced by an independent repair request.", ChangedAt = DateTime.UtcNow });
                }
                _context.ServiceRequests.Add(request);
                _context.RequestStatusHistories.Add(new RequestStatusHistory
                {
                    ServiceRequest = request, Status = "Pending", Notes = "Service request created."
                });
                var notificationUserId = await _context.Technicians.Where(t => t.TechnicianId == request.TechnicianId).Select(t => t.UserId).FirstOrDefaultAsync();
                if (request.ServiceCenterId.HasValue)
                    notificationUserId = await _context.ServiceCenters.Where(c => c.ServiceCenterId == request.ServiceCenterId).Select(c => c.UserId).FirstOrDefaultAsync();
                if (!string.IsNullOrEmpty(notificationUserId))
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = notificationUserId,
                        Title = "New service request",
                        Message = "A customer sent you a new service request.",
                        TargetUrl = request.ServiceCenterId.HasValue ? "/service-center-requests" : "/technician-requests",
                        CreatedAt = DateTime.UtcNow
                    });
                }
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                if (photoPath != null)
                {
                    var root = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
                    var path = Path.Combine(root, "uploads", "service-requests", Path.GetFileName(photoPath));
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }
                throw;
            }
            TempData["Success"] = "Service request HM-" + request.ServiceRequestId + " submitted successfully.";
            return RedirectToAction("Requests", "Requests", new { locationId = device!.CompanyLocationId });
        }
    }
}
