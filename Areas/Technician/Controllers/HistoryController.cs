using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Area("Technician")]
    [Authorize(Roles = "Technician")]
    public class HistoryController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public HistoryController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        [HttpGet("technician-history")]
        public async Task<IActionResult> History(string? search = null, string? payment = null, int pageNumber = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.ServiceRequests
                .Include(r => r.User)
                .Include(r => r.Device)
                .Include(r => r.Invoice)
                .Include(r => r.Payment)
                .Include(r => r.Review)
                .Include(r => r.ProblemReport)
                .AsNoTracking()
                .Where(r => r.Technician != null && r.Technician.UserId == userId &&
                    r.Technician.IsApproved && !r.Technician.IsRejected &&
                    r.Technician.TechnicianType == "Independent" &&
                    r.RequestStatus == "Completed");
            search = search?.Trim();
            if (!string.IsNullOrEmpty(search)) query = query.Where(r => r.Device.Name.Contains(search) || r.User.FullName.Contains(search) || r.ProblemTitle.Contains(search));
            if (payment == "Paid") query = query.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid");
            else if (payment == "Unpaid") query = query.Where(r => r.Payment == null || r.Payment.PaymentStatus != "Paid");
            var paged = await IndividualPaging.Apply(query.OrderByDescending(r => r.CompletedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, pageNumber);
            var requests = await paged.ToListAsync();
            return View(requests);
        }
    }
}
