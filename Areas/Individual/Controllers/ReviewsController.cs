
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
    public class ReviewsController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ReviewsController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("rate-technician")]
        public async Task<IActionResult> RateTechnician(int? serviceRequestId)
        {
            if (!serviceRequestId.HasValue)
                return RedirectToAction("ServicesHistory", "ServicesHistory");

            var userId = _userManager.GetUserId(User);
            var request = await _context.ServiceRequests
                .AsNoTracking()
                .Include(r => r.Payment)
                .Include(r => r.Device)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(r => r.ServiceRequestId == serviceRequestId.Value && r.UserId == userId);

            if (request == null) return NotFound();
            if (request.RequestStatus != "Completed" || request.TechnicianId == null || request.Payment?.PaymentStatus != "Paid")
                return BadRequest("Only completed and paid services with an assigned technician can be reviewed.");

            if (await _context.Reviews.AnyAsync(r => r.ServiceRequestId == request.ServiceRequestId))
            {
                TempData["Success"] = "This service has already been reviewed.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            return View(request);
        }

        [HttpPost("rate-technician")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RateTechnician(int serviceRequestId, int rating, string? comment)
        {
            var userId = _userManager.GetUserId(User);
            var request = await _context.ServiceRequests
                .Include(r => r.Payment)
                .FirstOrDefaultAsync(r => r.ServiceRequestId == serviceRequestId && r.UserId == userId);

            if (request == null) return NotFound();
            if (request.RequestStatus != "Completed" || request.TechnicianId == null || request.Payment?.PaymentStatus != "Paid")
                return BadRequest("Only completed and paid services with an assigned technician can be reviewed.");

            if (rating < 1 || rating > 5)
            {
                ModelState.AddModelError("rating", "Choose a rating between 1 and 5.");
            }
            if (comment?.Length > 600)
            {
                ModelState.AddModelError("comment", "Comment must not exceed 600 characters.");
            }
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Choose a rating from 1 to 5 and a comment of at most 600 characters.";
                return RedirectToAction(nameof(RateTechnician), new { serviceRequestId });
            }

            if (await _context.Reviews.AnyAsync(r => r.ServiceRequestId == serviceRequestId))
            {
                TempData["Success"] = "This service has already been reviewed.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }

            _context.Reviews.Add(new Review
            {
                ServiceRequestId = serviceRequestId,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            var notificationUserId = await _context.Technicians.Where(t => t.TechnicianId == request.TechnicianId).Select(t => t.UserId).FirstOrDefaultAsync();
            if (!string.IsNullOrEmpty(notificationUserId))
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = notificationUserId,
                    Title = "Customer feedback received",
                    Message = "You received a " + rating + "/5 rating for HM-" + serviceRequestId + ".",
                    TargetUrl = "/technician-history",
                    CreatedAt = DateTime.UtcNow
                });
            }
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                if (!await _context.Reviews.AsNoTracking().AnyAsync(r => r.ServiceRequestId == serviceRequestId)) throw;
                TempData["Error"] = "This service has already been reviewed.";
                return RedirectToAction("ServicesHistory", "ServicesHistory");
            }
            TempData["Success"] = "Thank you! Your review has been submitted.";
            return RedirectToAction("ServicesHistory", "ServicesHistory");
        }
    }
}
