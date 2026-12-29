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
            if (start > end || end == DateTime.MaxValue.Date || (end-start).TotalDays > 3660)
            {
                ViewBag.Error = "Invalid date range. Showing the current month.";
                start = new DateTime(today.Year, today.Month, 1);
                end = today;
            }
            var until = end.AddDays(1);
            var requests = await _db.ServiceRequests.AsNoTracking()
                .Include(r => r.Device).ThenInclude(d => d.Category)
                .Include(r => r.Device).ThenInclude(d => d.Company)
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
            var aiPayments = _db.SubscriptionTransactions.AsNoTracking().Where(t => t.Kind == "AI" && t.State == "Completed" && t.CreatedAt >= start && t.CreatedAt < until);
            ViewBag.AiRevenue = await aiPayments.SumAsync(t => t.Amount);
            ViewBag.Revenue = await _db.SubscriptionPayments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= start && p.PaidAt < until).SumAsync(p => p.Amount);
            ViewBag.ProviderRevenue = ViewBag.Revenue;
            ViewBag.Revenue = (decimal)ViewBag.Revenue + (decimal)ViewBag.AiRevenue;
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
                var completedAi = await aiPayments.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).ToListAsync();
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
                    ("Provider subscription revenue (JOD)", subscriptionPayments.Sum(p => p.Amount)),
                    ("AI subscription revenue (JOD, order creation date)", completedAi.Sum(p => p.Amount)),
                    ("Total platform revenue (JOD)", subscriptionPayments.Sum(p => p.Amount) + completedAi.Sum(p => p.Amount)),
                    ("Recorded service payments (JOD)", servicePayments.Sum(p => p.Amount))
                };
                if (export == "pdf")
                    return ExportPdf(start, end, summary, requests, servicePayments, subscriptionPayments, completedAi);
                return ExportExcel(start, end, summary, requests, servicePayments, subscriptionPayments, completedAi);
            }
            return View(requests);
        }
        private IActionResult ExportPdf(DateTime start, DateTime end,
            (string Label, decimal Value)[] summary, List<ServiceRequest> requests, List<Payment> servicePayments, List<SubscriptionPayment> subscriptionPayments, List<SubscriptionTransaction> aiPayments)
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
                        header.Item().Text($"Period: {start:yyyy-MM-dd} to {end:yyyy-MM-dd} | Issued: {DateTime.UtcNow:yyyy-MM-dd}");
                    });
                    page.Content().PaddingVertical(16).Column(column =>
                    {
                        column.Spacing(7);
                        column.Item().Text("Scope: individual customers and company accounts. Request rows identify account type and company. Service payments are separate from platform revenue.").FontSize(10);
                        column.Item().Text("Performance summary").Bold().FontSize(15);
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.RelativeColumn(3); c.RelativeColumn(); });
                            table.Header(h => { h.Cell().Background("#123B5D").Padding(7).Text("Metric").FontColor("#FFFFFF").Bold(); h.Cell().Background("#123B5D").Padding(7).AlignRight().Text("Value").FontColor("#FFFFFF").Bold(); });
                            foreach (var item in summary)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#DDE9EC").Padding(6).Text(item.Label);
                                table.Cell().BorderBottom(1).BorderColor("#DDE9EC").Padding(6).AlignRight().Text(item.Value.ToString("0.##")).Bold();
                            }
                        });
                        column.Item().PaddingTop(12).Text((end-start).TotalDays < 32 ? "Requests by day" : "Requests by month").Bold().FontSize(15);
                        foreach (var point in Trend(start, end, requests))
                            column.Item().Row(row => { row.ConstantItem(94).Text(point.Label); row.RelativeItem().PaddingVertical(3).Height(9).Background("#E6F2F0").Row(bar => { if (point.Count > 0) bar.RelativeItem(point.Count).Background("#2A9D8F"); bar.RelativeItem(Math.Max(1, requests.Count - point.Count)); }); row.ConstantItem(36).AlignRight().Text(point.Count.ToString()); });
                        column.Item().PaddingTop(12).Text("Request status breakdown").Bold().FontSize(15);
                        foreach (var group in requests.GroupBy(r => r.RequestStatus).OrderByDescending(g => g.Count()))
                            column.Item().Text($"{group.Key}: {group.Count()}");
                        column.Item().PaddingTop(12).Text("Requests by category").Bold().FontSize(15);
                        foreach (var category in requests.GroupBy(r => r.Device.Category.Name).OrderByDescending(g => g.Count()))
                            column.Item().Text($"{category.Key}: {category.Count()}");
                        if (requests.Count == 0)
                            column.Item().Text("No requests in this period.");
                        column.Item().PaddingTop(12).Text("Request records").Bold().FontSize(15);
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.ConstantColumn(55); c.ConstantColumn(65); c.ConstantColumn(68); c.RelativeColumn(2); c.RelativeColumn(); });
                            table.Header(h => { foreach (var label in new[] { "Reference", "Created", "Account type", "Device / company", "Status" }) h.Cell().Background("#123B5D").Padding(5).Text(label).FontColor("#FFFFFF").Bold(); });
                            foreach (var request in requests.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId))
                            {
                                foreach (var value in new[] { "HM-" + request.ServiceRequestId, request.CreatedAt.ToString("yyyy-MM-dd"), request.Device.CompanyId.HasValue ? "Company" : "Individual", request.Device.Name + (request.Device.Company == null ? "" : " | " + request.Device.Company.Name), request.RequestStatus })
                                    table.Cell().BorderBottom(1).BorderColor("#DDE9EC").Padding(5).Text(value);
                            }
                        });
                        column.Item().PaddingTop(12).Text("Payment records").Bold().FontSize(15);
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.RelativeColumn(2); c.ConstantColumn(82); c.ConstantColumn(72); c.RelativeColumn(); });
                            table.Header(h => { foreach (var label in new[] { "Reference", "Date", "Amount (JOD)", "Type" }) h.Cell().Background("#123B5D").Padding(5).Text(label).FontColor("#FFFFFF").Bold(); });
                            foreach (var pay in servicePayments.Select(p => ("HM-" + p.ServiceRequestId, p.PaidAt?.ToString("yyyy-MM-dd") ?? "—", p.Amount, "Service"))
                                .Concat(subscriptionPayments.Select(p => ("SUB-" + p.SubscriptionPaymentId, p.PaidAt?.ToString("yyyy-MM-dd") ?? "—", p.Amount, "Provider")))
                                .Concat(aiPayments.Select(p => (p.Id.ToString(), p.CreatedAt.ToString("yyyy-MM-dd"), p.Amount, "AI (created)"))))
                            {
                                foreach (var value in new[] { pay.Item1, pay.Item2, pay.Item3.ToString("N2"), pay.Item4 })
                                    table.Cell().BorderBottom(1).BorderColor("#DDE9EC").Padding(5).Text(value);
                            }
                        });
                        column.Item().PaddingTop(10).Text("Service payments are not platform revenue. AI revenue uses completed orders grouped by order creation date; capture date is not stored. Completion rate describes current status of requests created during the period.").FontSize(9);
                    });
                    page.Footer().AlignRight().Text(t => { t.Span("Page "); t.CurrentPageNumber(); });
                });
            }).GeneratePdf();
            return File(pdf, "application/pdf", $"HOMEmind_Report_{start:yyyyMMdd}_{end:yyyyMMdd}.pdf");
        }

        private IActionResult ExportExcel(DateTime start, DateTime end,
            (string Label, decimal Value)[] summary, List<ServiceRequest> requests,
            List<Payment> servicePayments, List<SubscriptionPayment> subscriptionPayments, List<SubscriptionTransaction> aiPayments)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Summary");
            sheet.Cell(1, 1).Value = "HOMEmind | Platform report (individuals and companies)";
            sheet.Cell(2, 1).Value = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd} | Issued: {DateTime.UtcNow:yyyy-MM-dd}";
            sheet.Cell(2, 3).Value = "Includes request status, customer type, subscription revenue and service payments. See Notes for definitions.";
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
            WriteHeaders(sheet, "Request ID", "Created (UTC)", "Account type", "Company", "Device", "Category", "Status");
            row = 2;
            foreach (var request in requests)
            {
                sheet.Cell(row, 1).Value = $"HM-{request.ServiceRequestId}";
                sheet.Cell(row, 2).Value = request.CreatedAt;
                sheet.Cell(row, 3).Value = request.Device.CompanyId.HasValue ? "Company" : "Individual";
                sheet.Cell(row, 4).Value = request.Device.Company?.Name ?? "";
                sheet.Cell(row, 5).Value = request.Device.Name;
                sheet.Cell(row, 6).Value = request.Device.Category.Name;
                sheet.Cell(row, 7).Value = request.RequestStatus;
                row++;
            }
            sheet.Column(2).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 7);
            sheet = workbook.Worksheets.Add("Request Status");
            WriteHeaders(sheet, "Status", "Requests");
            row = 2;
            foreach (var group in requests.GroupBy(r => r.RequestStatus).OrderByDescending(g => g.Count()))
            {
                sheet.Cell(row, 1).Value = group.Key;
                sheet.Cell(row++, 2).Value = group.Count();
            }
            FormatSheet(sheet, 1, 2);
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
            sheet = workbook.Worksheets.Add("Request Trend");
            WriteHeaders(sheet, "Period", "Requests");
            row = 2;
            foreach (var point in Trend(start, end, requests))
            {
                sheet.Cell(row, 1).Value = point.Label;
                sheet.Cell(row, 2).Value = point.Count;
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
            sheet.Column(3).Style.NumberFormat.Format = "#,##0.00";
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
            sheet.Column(3).Style.NumberFormat.Format = "#,##0.00";
            sheet.Column(5).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 5);
            sheet = workbook.Worksheets.Add("AI Payments");
            WriteHeaders(sheet, "Transaction ID", "Account ID", "Amount (JOD)", "Method", "Order created (UTC)", "State");
            row = 2;
            foreach (var payment in aiPayments)
            {
                sheet.Cell(row, 1).Value = payment.Id.ToString();
                sheet.Cell(row, 2).Value = payment.UserId;
                sheet.Cell(row, 3).Value = payment.Amount;
                sheet.Cell(row, 4).Value = "PayPal";
                sheet.Cell(row, 5).Value = payment.CreatedAt;
                sheet.Cell(row, 6).Value = payment.State;
                row++;
            }
            sheet.Column(3).Style.NumberFormat.Format = "#,##0.00";
            sheet.Column(5).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            FormatSheet(sheet, 1, 6);
            var notes = workbook.Worksheets.Add("Notes");
            notes.Cell(1, 1).Value = "Definitions";
            notes.Cell(2, 1).Value = "Only completed AI orders and paid provider subscriptions contribute to platform revenue.";
            notes.Cell(3, 1).Value = "AI transaction period uses order creation date because capture date is not stored.";
            notes.Cell(4, 1).Value = "Service payments belong to service providers, not platform revenue.";
            notes.Cell(5, 1).Value = "Completion rate reflects current status for requests created in the selected period.";
            notes.Cell(6, 1).Value = "Request account type is inferred from the device owner; company name is shown for company equipment.";
            FormatSheet(notes, 1, 1);
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"HOMEmind_Report_{start:yyyyMMdd}_{end:yyyyMMdd}.xlsx");
        }

        private static IEnumerable<(string Label, int Count)> Trend(DateTime start, DateTime end, List<ServiceRequest> requests)
        {
            bool daily = (end - start).TotalDays < 32;
            var groups = requests.GroupBy(r => daily ? r.CreatedAt.Date : new DateTime(r.CreatedAt.Year, r.CreatedAt.Month, 1))
                .ToDictionary(g => g.Key, g => g.Count());
            var cursor = daily ? start : new DateTime(start.Year, start.Month, 1);
            while (cursor <= end)
            {
                yield return (cursor.ToString(daily ? "yyyy-MM-dd" : "yyyy-MM"), groups.GetValueOrDefault(cursor));
                if (daily) cursor = cursor.AddDays(1);
                else { if (cursor.Year == 9999 && cursor.Month == 12) yield break; cursor = cursor.AddMonths(1); }
            }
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
            foreach (var col in sheet.Columns(1, columns)) col.Width = Math.Clamp(col.Width, 14, 65);
            sheet.Style.Alignment.WrapText = true;
            var last = sheet.LastRowUsed()?.RowNumber() ?? headerRow;
            if (last > headerRow) sheet.Range(headerRow, 1, last, columns).SetAutoFilter();
            sheet.SheetView.FreezeRows(headerRow);
        }
    }
}
