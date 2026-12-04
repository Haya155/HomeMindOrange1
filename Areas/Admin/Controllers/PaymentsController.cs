using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public PaymentsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("admin-payments")]
        public async Task<IActionResult> Payments(string? search, string? status, string? method, string? type)
        {
            var service = _db.Payments.AsNoTracking();
            var subs = _db.SubscriptionPayments.AsNoTracking();
            ViewBag.ServicePaid = await service.Where(p => p.PaymentStatus == "Paid").SumAsync(p => p.Amount);
            ViewBag.SubscriptionPaid = await subs.Where(p => p.PaymentStatus == "Paid").SumAsync(p => p.Amount);
            ViewBag.Pending = await service.CountAsync(p => p.PaymentStatus == "Pending") + await subs.CountAsync(p => p.PaymentStatus == "Pending");
            ViewBag.Total = await service.CountAsync() + await subs.CountAsync();
            ViewBag.Statuses = await service.Select(p => p.PaymentStatus).Union(subs.Select(p => p.PaymentStatus)).OrderBy(s => s).ToListAsync();
            ViewBag.Methods = await service.Select(p => p.PaymentMethod).Union(subs.Select(p => p.PaymentMethod)).Where(m => m != "").OrderBy(m => m).ToListAsync();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpper();
                var reference = term.TrimStart('#');
                if (reference.StartsWith("HM-")) reference = reference[3..];
                service = service.Where(p => p.ServiceRequestId.ToString().Contains(reference)
                    || p.ServiceRequest.User.FullName.ToUpper().Contains(term)
                    || (p.ServiceRequest.Device.Company != null && p.ServiceRequest.Device.Company.Name.ToUpper().Contains(term)));
                subs = subs.Where(p => p.ProviderSubscriptionId.ToString().Contains(term)
                    || (p.Subscription.Company != null && p.Subscription.Company.Name.ToUpper().Contains(term))
                    || (p.Subscription.ServiceCenter != null && p.Subscription.ServiceCenter.Name.ToUpper().Contains(term))
                    || (p.Subscription.Technician != null && p.Subscription.Technician.User != null && p.Subscription.Technician.User.FullName.ToUpper().Contains(term)));
            }
            if (!string.IsNullOrEmpty(status)) { service = service.Where(p => p.PaymentStatus == status); subs = subs.Where(p => p.PaymentStatus == status); }
            if (!string.IsNullOrEmpty(method)) { service = service.Where(p => p.PaymentMethod == method); subs = subs.Where(p => p.PaymentMethod == method); }
            var payments = type == "Subscription" ? new List<Payment>() : await service
                .Include(p => p.ServiceRequest).ThenInclude(r => r.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Device).ThenInclude(d => d.Company)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Invoice)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Technician).ThenInclude(t => t!.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.ServiceCenter)
                .OrderByDescending(p => p.PaymentId).ToListAsync();
            var subscriptions = type == "Service" ? new List<SubscriptionPayment>() : await subs
                .Include(p => p.Subscription).ThenInclude(s => s.Plan)
                .Include(p => p.Subscription).ThenInclude(s => s.Company)
                .Include(p => p.Subscription).ThenInclude(s => s.ServiceCenter)
                .Include(p => p.Subscription).ThenInclude(s => s.Technician).ThenInclude(t => t!.User)
                .OrderByDescending(p => p.SubscriptionPaymentId).ToListAsync();
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Method = method;
            ViewBag.Type = type;
            ViewBag.SubscriptionPayments = subscriptions;
            return View(payments);
        }
    }
}
