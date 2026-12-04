using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public ReportsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        [HttpGet("admin-reports")]
        public async Task<IActionResult> Reports(DateTime? from, DateTime? to, string? export = null)
        {
            var today = DateTime.UtcNow.Date;
            var start = from?.Date ?? new DateTime(today.Year, today.Month, 1);
            var end = to?.Date ?? today;
            if (start > end || end == DateTime.MaxValue.Date)
            {
                ViewBag.Error = "Invalid date range. Showing the current month.";
                start = new DateTime(today.Year, today.Month, 1);
                end = today;
            }
            var until = end.AddDays(1);
            var requests = await _db.ServiceRequests.AsNoTracking()
                .Include(r => r.Device).ThenInclude(d => d.Category)
                .Where(r => r.CreatedAt >= start && r.CreatedAt < until)
                .ToListAsync();
            int completed = requests.Count(r => r.RequestStatus == "Completed");
            double rate = 0;
            if (requests.Count > 0)
            {
                rate = Math.Round(completed * 100.0 / requests.Count, 1);
            }
            var individuals = await _users.GetUsersInRoleAsync("Individual");
            var companies = await _users.GetUsersInRoleAsync("CompanyAdmin");
            ViewBag.Individuals = individuals.Count(u => u.CreatedAt >= start && u.CreatedAt < until);
            ViewBag.Companies = companies.Count(u => u.CreatedAt >= start && u.CreatedAt < until);
            ViewBag.Completed = completed;
            ViewBag.Rate = rate;
            ViewBag.Technicians = await _db.Technicians.CountAsync(t => t.TechnicianType == "Independent");
            ViewBag.Approved = await _db.Technicians.CountAsync(t => t.TechnicianType == "Independent" && t.IsApproved && !t.IsRejected);
            ViewBag.Centers = await _db.ServiceCenters.CountAsync();
            ViewBag.Revenue = await _db.SubscriptionPayments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= start && p.PaidAt < until).SumAsync(p => p.Amount);
            ViewBag.ServicePaid = await _db.Payments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= start && p.PaidAt < until).SumAsync(p => p.Amount);
            ViewBag.From = start.ToString("yyyy-MM-dd");
            ViewBag.To = end.ToString("yyyy-MM-dd");
            if (export == "pdf" || export == "excel")
            {
                var servicePayments = await _db.Payments.AsNoTracking()
                    .Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= start && p.PaidAt < until)
                    .ToListAsync();
                var subscriptionPayments = await _db.SubscriptionPayments.AsNoTracking()
                    .Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= start && p.PaidAt < until)
                    .ToListAsync();
                var summary = new (string Label, decimal Value)[]
                {
                    ("Requests created", requests.Count),
                    ("Completed requests", completed),
                    ("Completion rate (%)", (decimal)rate),
                    ("New individuals", (int)ViewBag.Individuals),
                    ("New company accounts", (int)ViewBag.Companies),
                    ("Independent technicians (current)", (int)ViewBag.Technicians),
                    ("Approved technicians (current)", (int)ViewBag.Approved),
                    ("Service centers (current)", (int)ViewBag.Centers),
                    ("Subscription revenue (JOD)", subscriptionPayments.Sum(p => p.Amount)),
                    ("Recorded service payments (JOD)", servicePayments.Sum(p => p.Amount))
                };
                if (export == "pdf")
                    return ExportPdf(start, end, summary, requests);
                return ExportExcel(start, end, summary, requests, servicePayments, subscriptionPayments);
            }
            return View(requests);
        }
        private IActionResult ExportPdf(DateTime start, DateTime end,
            (string Label, decimal Value)[] summary, List<ServiceRequest> requests)
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(QuestPDF.Helpers.PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(t => t.FontSize(11));
                    page.Header().Column(header =>
                    {
                        header.Item().Text("HOMEmind | Performance Report").FontSize(21).Bold().FontColor("#123B5D");
                        header.Item().Text($"Period: {start:yyyy-MM-dd} to {end:yyyy-MM-dd}");
                    });
                    page.Content().PaddingVertical(16).Column(column =>
                    {
                        column.Spacing(7);
                        column.Item().Text("Summary").Bold().FontSize(15);
                        foreach (var item in summary)
                            column.Item().Text($"{item.Label}: {item.Value:0.##}");
                        column.Item().PaddingTop(12).Text("Requests by month").Bold().FontSize(15);
                        foreach (var month in requests.GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month }).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month))
                            column.Item().Text($"{month.Key.Year}-{month.Key.Month:00}: {month.Count()}");
                        column.Item().PaddingTop(12).Text("Requests by category").Bold().FontSize(15);
                        foreach (var category in requests.GroupBy(r => r.Device.Category.Name).OrderByDescending(g => g.Count()))
                            column.Item().Text($"{category.Key}: {category.Count()}");
                        if (requests.Count == 0)
                            column.Item().Text("No requests in this period.");
                        column.Item().PaddingTop(10).Text("Service payments are not platform revenue.");
                    });
                    page.Footer().AlignRight().Text(t => { t.Span("Page "); t.CurrentPageNumber(); });
                });
            }).GeneratePdf();
            return File(pdf, "application/pdf", $"HOMEmind_Report_{start:yyyyMMdd}_{end:yyyyMMdd}.pdf");
        }

        private IActionResult ExportExcel(DateTime start, DateTime end,
            (string Label, decimal Value)[] summary, List<ServiceRequest> requests,
            List<Payment> servicePayments, List<SubscriptionPayment> subscriptionPayments)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Summary");
            sheet.Cell(1, 1).Value = "HOMEmind Performance Report";
            sheet.Cell(2, 1).Value = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd}";
            sheet.Cell(3, 1).Value = "Metric";
            sheet.Cell(3, 2).Value = "Value";
            int row = 4;
            foreach (var item in summary)
            {
                sheet.Cell(row, 1).Value = item.Label;
                sheet.Cell(row, 2).Value = item.Value;
                row++;
            }
            FormatSheet(sheet, 3, 2);
            sheet = workbook.Worksheets.Add("Requests");
            WriteHeaders(sheet, "Request ID", "Created (UTC)", "Device", "Category", "Status");
            row = 2;
            foreach (var request in requests)
            {
                sheet.Cell(row, 1).Value = $"HM-{request.ServiceRequestId}";
                sheet.Cell(row, 2).Value = request.CreatedAt;
                sheet.Cell(row, 3).Value = request.Device.Name;
                sheet.Cell(row, 4).Value = request.Device.Category.Name;
                sheet.Cell(row, 5).Value = request.RequestStatus;
                row++;
            }
            sheet.Column(2).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 5);
            sheet = workbook.Worksheets.Add("Categories");
            WriteHeaders(sheet, "Category", "Requests");
            row = 2;
            foreach (var category in requests.GroupBy(r => r.Device.Category.Name).OrderByDescending(g => g.Count()))
            {
                sheet.Cell(row, 1).Value = category.Key;
                sheet.Cell(row, 2).Value = category.Count();
                row++;
            }
            FormatSheet(sheet, 1, 2);
            sheet = workbook.Worksheets.Add("Monthly Requests");
            WriteHeaders(sheet, "Month", "Requests");
            row = 2;
            foreach (var month in requests.GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month }).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month))
            {
                sheet.Cell(row, 1).Value = $"{month.Key.Year}-{month.Key.Month:00}";
                sheet.Cell(row, 2).Value = month.Count();
                row++;
            }
            FormatSheet(sheet, 1, 2);
            sheet = workbook.Worksheets.Add("Service Payments");
            WriteHeaders(sheet, "Payment ID", "Request ID", "Amount (JOD)", "Method", "Paid at (UTC)");
            row = 2;
            foreach (var payment in servicePayments)
            {
                sheet.Cell(row, 1).Value = payment.PaymentId;
                sheet.Cell(row, 2).Value = $"HM-{payment.ServiceRequestId}";
                sheet.Cell(row, 3).Value = payment.Amount;
                sheet.Cell(row, 4).Value = payment.PaymentMethod;
                if (payment.PaidAt.HasValue) sheet.Cell(row, 5).Value = payment.PaidAt.Value;
                row++;
            }
            sheet.Column(5).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 5);
            sheet = workbook.Worksheets.Add("Subscription Payments");
            WriteHeaders(sheet, "Payment ID", "Subscription ID", "Amount (JOD)", "Method", "Paid at (UTC)");
            row = 2;
            foreach (var payment in subscriptionPayments)
            {
                sheet.Cell(row, 1).Value = payment.SubscriptionPaymentId;
                sheet.Cell(row, 2).Value = payment.ProviderSubscriptionId;
                sheet.Cell(row, 3).Value = payment.Amount;
                sheet.Cell(row, 4).Value = payment.PaymentMethod;
                if (payment.PaidAt.HasValue) sheet.Cell(row, 5).Value = payment.PaidAt.Value;
                row++;
            }
            sheet.Column(5).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 5);
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"HOMEmind_Report_{start:yyyyMMdd}_{end:yyyyMMdd}.xlsx");
        }

        private void WriteHeaders(IXLWorksheet sheet, params string[] headers)
        {
            for (int i = 0; i < headers.Length; i++)
                sheet.Cell(1, i + 1).Value = headers[i];
        }

        private void FormatSheet(IXLWorksheet sheet, int headerRow, int columns)
        {
            var header = sheet.Range(headerRow, 1, headerRow, columns);
            header.Style.Font.Bold = true;
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#123B5D");
            sheet.Columns(1, columns).AdjustToContents();
            sheet.SheetView.FreezeRows(headerRow);
        }
    }
}
