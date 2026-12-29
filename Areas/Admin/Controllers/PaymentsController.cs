using HomeMindOrange1.Areas.Admin.Infrastructure;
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
        public async Task<IActionResult> Payments(string? search, string? status, string? method, string? type, int pageNumber = 1)
        {
            var service = _db.Payments.AsNoTracking();
            var subs = _db.SubscriptionPayments.AsNoTracking();
            var ai = _db.SubscriptionTransactions.AsNoTracking().Where(t => t.Kind == "AI");
            type = type == "Subscription" || type == "AI" ? type : "Service";
            ViewBag.AiPaid = await ai.Where(t => t.State == "Completed").SumAsync(t => t.Amount);
            ViewBag.ServicePaid = await service.Where(p => p.PaymentStatus == "Paid").SumAsync(p => p.Amount);
            ViewBag.SubscriptionPaid = await subs.Where(p => p.PaymentStatus == "Paid").SumAsync(p => p.Amount);
            ViewBag.Pending = await service.CountAsync(p => p.PaymentStatus == "Pending") + await subs.CountAsync(p => p.PaymentStatus == "Pending") + await ai.CountAsync(t => t.State == "Created" || t.State == "Capturing" || t.State == "Pending");
            ViewBag.Total = await service.CountAsync() + await subs.CountAsync() + await ai.CountAsync();
            ViewBag.Statuses = type == "AI" ? await ai.Select(t => t.State).Distinct().OrderBy(x => x).ToListAsync() : type == "Service" ? await service.Select(p => p.PaymentStatus).Distinct().OrderBy(x => x).ToListAsync() : await subs.Select(p => p.PaymentStatus).Distinct().OrderBy(x => x).ToListAsync();
            ViewBag.Methods = type == "AI" ? new List<string> { "PayPal" } : await service.Select(p => p.PaymentMethod).Union(subs.Select(p => p.PaymentMethod)).Where(m => m != "").OrderBy(m => m).ToListAsync();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpper();
                var reference = term.TrimStart('#');
                if (reference.StartsWith("HM-")) reference = reference[3..];
            if (reference.Length == 0) reference = term;
                ai = ai.Where(t => t.Id.ToString().ToUpper().Contains(term) || t.UserId.ToUpper().Contains(term) || _db.Users.Any(u => u.Id == t.UserId && (u.FullName.ToUpper().Contains(term) || (u.Email ?? "").ToUpper().Contains(term))) || _db.Companies.Any(c => c.UserId == t.UserId && c.Name.ToUpper().Contains(term)));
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
            if (!string.IsNullOrEmpty(status)) ai = ai.Where(t => t.State == status);
            if (!string.IsNullOrEmpty(method) && method != "PayPal") ai = ai.Where(t => false);
            var payments = type != "Service" ? new List<Payment>() : await (await this.PageAsync(service.OrderByDescending(p => p.PaymentId), pageNumber))
                .Include(p => p.ServiceRequest).ThenInclude(r => r.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Device).ThenInclude(d => d.Company)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Invoice)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Technician).ThenInclude(t => t!.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.ServiceCenter)
                .OrderByDescending(p => p.PaymentId).ToListAsync();
            var subscriptions = type != "Subscription" ? new List<SubscriptionPayment>() : await (await this.PageAsync(subs.OrderByDescending(p => p.SubscriptionPaymentId), pageNumber))
                .Include(p => p.Subscription).ThenInclude(s => s.Plan)
                .Include(p => p.Subscription).ThenInclude(s => s.Company)
                .Include(p => p.Subscription).ThenInclude(s => s.ServiceCenter)
                .Include(p => p.Subscription).ThenInclude(s => s.Technician).ThenInclude(t => t!.User)
                .OrderByDescending(p => p.SubscriptionPaymentId).ToListAsync();
            var aiRows = type == "AI" ? await (await this.PageAsync(ai.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Id), pageNumber)).ToListAsync() : new List<SubscriptionTransaction>();
            var userIds = aiRows.Select(t => t.UserId).Distinct().ToArray();
            var names = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName);
            var companies = await _db.Companies.AsNoTracking().Where(c => userIds.Contains(c.UserId)).Select(c => new { c.UserId, c.Name }).ToListAsync();
            foreach (var c in companies) names[c.UserId] = c.Name;
            ViewBag.AiPayments = aiRows;
            ViewBag.AiNames = names;
            ViewBag.AiCompanyIds = companies.Select(c => c.UserId).ToHashSet();
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Method = method;
            ViewBag.Type = type;
            ViewBag.SubscriptionPayments = subscriptions;
            return View(payments);
        }
    }
}
