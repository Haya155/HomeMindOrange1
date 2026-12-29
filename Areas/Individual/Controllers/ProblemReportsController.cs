
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class ProblemReportsController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProblemReportsController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _context = context;
            _environment = environment;
        }

        [HttpPost("report-service-delay"), ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportDelay(int id, string details)
        {
            if (string.IsNullOrWhiteSpace(details) || details.Trim().Length > 2000) return BadRequest("Enter a description up to 2000 characters.");
            var uid = _userManager.GetUserId(User);
            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT ServiceRequestId FROM dbo.ServiceRequests WITH (UPDLOCK, HOLDLOCK) WHERE ServiceRequestId = {id}");
            var request = await _context.ServiceRequests.Include(r => r.ProblemReport).SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == uid && r.Device.UserId == uid);
            if (request == null) return NotFound();
            if (request.RequestStatus is not ("Pending" or "Assigned" or "WaitingApproval" or "InProgress")) return BadRequest("This request is no longer active.");
            if (request.ProblemReport != null) return Conflict("A report already exists. Check its status in service history.");
            _context.ServiceProblemReports.Add(new ServiceProblemReport { ServiceRequestId = id, ProblemType = "Provider not responding", Details = details.Trim() });
            await NotifyAdminsAsync(id);
            await _context.SaveChangesAsync(); await tx.CommitAsync();
            TempData["Success"] = "Your report was sent to the administrator.";
            return RedirectToAction("ServicesHistory", "ServicesHistory");
        }

        private async Task NotifyAdminsAsync(int id)
        {
            var admins = await (from u in _context.UserRoles join r in _context.Roles on u.RoleId equals r.Id where r.Name == "Admin" select u.UserId).Distinct().ToListAsync();
            foreach (var admin in admins) _context.Notifications.Add(new Notification { UserId = admin, Title = "Service problem report", Message = "Review request HM-" + id, TargetUrl = "/admin-request-details?id=" + id });
        }

        [HttpGet("report-problem")]
        public async Task<IActionResult> ReportProblem(int? serviceRequestId)
        {
            if (!serviceRequestId.HasValue)
                return RedirectToAction("ServicesHistory", "ServicesHistory");

            var userId = _userManager.GetUserId(User);

            var request = await _context.ServiceRequests
                .AsNoTracking()
                .Include(r => r.Device).Include(r => r.Invoice)
                .FirstOrDefaultAsync(r =>
                    r.ServiceRequestId == serviceRequestId.Value &&
                    r.UserId == userId);

            if (request == null)
                return NotFound();

            if (!(request.RequestStatus == "AwaitingPayment" && request.Invoice != null) &&
                (request.RequestStatus != "Completed" || !request.CompletedAt.HasValue ||
                 request.CompletedAt.Value > DateTime.UtcNow || request.CompletedAt.Value.AddDays(14) < DateTime.UtcNow))
            {
                TempData["Error"] = "This service is not eligible for a problem report.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            if (await _context.ServiceProblemReports
                .AnyAsync(p => p.ServiceRequestId == request.ServiceRequestId))
            {
                TempData["Error"] = "A problem report already exists for this service.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            return View(request);
        }

        [HttpPost("report-problem")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> ReportProblem(
            int serviceRequestId,
            string problemType,
            string details,
            IFormFile? photo)
        {
            var userId = _userManager.GetUserId(User);

            var request = await _context.ServiceRequests.Include(r => r.Invoice)
                .FirstOrDefaultAsync(r =>
                    r.ServiceRequestId == serviceRequestId &&
                    r.UserId == userId);

            if (request == null)
                return NotFound();

            if (!(request.RequestStatus == "AwaitingPayment" && request.Invoice != null) &&
                (request.RequestStatus != "Completed" || !request.CompletedAt.HasValue ||
                 request.CompletedAt.Value > DateTime.UtcNow || request.CompletedAt.Value.AddDays(14) < DateTime.UtcNow))
            {
                TempData["Error"] = "This service is not eligible for a problem report.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            if (await _context.ServiceProblemReports
                .AnyAsync(p => p.ServiceRequestId == serviceRequestId))
            {
                TempData["Error"] = "A report already exists for this service.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            var allowedTypes = new[]
            {
        "The same problem came back",
        "A new problem appeared after the repair",
        "The work was not what was agreed",
        "The price was higher than the approved estimate",
        "The technician's behavior",
        "Other"
    };

            if (string.IsNullOrWhiteSpace(problemType) ||
                !allowedTypes.Contains(problemType) ||
                string.IsNullOrWhiteSpace(details) ||
                details.Trim().Length > 2000)
            {
                TempData["Error"] = "Please provide a valid problem type and description (maximum 2000 characters).";
                return RedirectToAction(nameof(ReportProblem), new { serviceRequestId });
            }

            byte[]? photoBytes = null;
            string? extension = null;

            if (photo != null && photo.Length > 0)
            {
                if (photo.Length > 5 * 1024 * 1024)
                {
                    TempData["Error"] = "Maximum photo size is 5 MB.";
                    return RedirectToAction(nameof(ReportProblem), new { serviceRequestId });
                }

                extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

                if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(extension))
                {
                    TempData["Error"] = "Only JPG, PNG or WebP images are allowed.";
                    return RedirectToAction(nameof(ReportProblem), new { serviceRequestId });
                }

                using var stream = new MemoryStream();
                await photo.CopyToAsync(stream);
                photoBytes = stream.ToArray();

                bool jpg = photoBytes.Length >= 3 &&
                           photoBytes[0] == 255 &&
                           photoBytes[1] == 216 &&
                           photoBytes[2] == 255;

                bool png = photoBytes.Length >= 8 &&
                           photoBytes.Take(8).SequenceEqual(
                               new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

                bool webp = photoBytes.Length >= 12 &&
                            System.Text.Encoding.ASCII.GetString(photoBytes, 0, 4) == "RIFF" &&
                            System.Text.Encoding.ASCII.GetString(photoBytes, 8, 4) == "WEBP";

                if (!((jpg && (extension == ".jpg" || extension == ".jpeg")) ||
                      (png && extension == ".png") ||
                      (webp && extension == ".webp")))
                {
                    TempData["Error"] = "Invalid image file.";
                    return RedirectToAction(nameof(ReportProblem), new { serviceRequestId });
                }
            }

            string? photoPath = null;

            if (photoBytes != null)
            {
                var webRoot = _environment.WebRootPath ??
                              Path.Combine(_environment.ContentRootPath, "wwwroot");

                var folder = Path.Combine(webRoot, "uploads", "problem-reports");
                Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid().ToString("N") + extension;

                await System.IO.File.WriteAllBytesAsync(
                    Path.Combine(folder, fileName), photoBytes);

                photoPath = "/uploads/problem-reports/" + fileName;
            }

            var report = new ServiceProblemReport
            {
                ServiceRequestId = serviceRequestId,
                ProblemType = problemType,
                Details = details.Trim(),
                PhotoPath = photoPath,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                _context.ServiceProblemReports.Add(report);
                await NotifyAdminsAsync(serviceRequestId);
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (photoPath != null)
                {
                    var webRoot = _environment.WebRootPath ??
                                  Path.Combine(_environment.ContentRootPath, "wwwroot");

                    var physicalPath = Path.Combine(
                        webRoot, "uploads", "problem-reports",
                        Path.GetFileName(photoPath));

                    if (System.IO.File.Exists(physicalPath))
                        System.IO.File.Delete(physicalPath);
                }

                throw;
            }

            TempData["Success"] = "Your problem report was submitted successfully.";

            return RedirectToAction("ServicesHistory", "ServicesHistory");
        }
    }
}
