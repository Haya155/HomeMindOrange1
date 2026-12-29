using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class ReportsController(ApplicationDbContext db) : CompanyControllerBase(db)
{
    private readonly ApplicationDbContext _db = db;

    [HttpGet("company-reports/snapshot")]
    public async Task<IActionResult> Snapshot(int? locationId, string type = "branches")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (!companyId.HasValue) return Forbid();
        if (type != "branches" && type != "assets") return BadRequest();
        var data = await CompanyInsights.Load(_db, companyId.Value, locationId);
        static string Cell(string? value)
        {
            value ??= "";
            if (value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') || value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@') || value.StartsWith('\t') || value.StartsWith('\r')) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        static string Money(decimal? value) => value?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        var csv = new System.Text.StringBuilder();
        if (type == "branches")
        {
            csv.AppendLine("Branch,Devices,Open requests,Paid this month JOD,Monthly budget JOD,Remaining JOD,Completed repairs this month,Completed services this month");
            foreach (var b in data.Branches)
                csv.AppendLine(string.Join(",", Cell(b.Name), b.Devices.ToString(), b.Open.ToString(), Money(b.Paid), Money(b.Budget), Money(b.Budget - b.Paid), b.RepairsThisMonth.ToString(), b.ServicesThisMonth.ToString()));
        }
        else
        {
            csv.AppendLine("Device,Branch,Completed repairs,Lifetime paid JOD,Original purchase price JOD,Maintenance due,Warranty end");
            foreach (var a in data.Assets)
                csv.AppendLine(string.Join(",", Cell(a.Name), Cell(a.Branch), a.Repairs.ToString(), Money(a.Paid), Money(a.PurchasePrice), a.Due?.ToString("yyyy-MM-dd") ?? "", a.Warranty?.ToString("yyyy-MM-dd") ?? ""));
        }
        return File(System.Text.Encoding.UTF8.GetBytes("\uFEFF" + csv.ToString()), "text/csv; charset=utf-8", "company-" + type + ".csv");
    }
    [HttpGet("company-reports")]
    public async Task<IActionResult> Reports(int? locationId, DateTime? from, DateTime? to, bool download = false, bool financial = false, string? format = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (companyId == null) return Forbid();
        if (!ModelState.IsValid || from?.Date == DateTime.MinValue.Date || to?.Date == DateTime.MaxValue.Date || (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)) return BadRequest("Invalid date range.");
        ViewBag.Financial = financial;
        var items = await _db.ServiceRequests.AsNoTracking()
            .Where(r => r.Device.CompanyId == companyId && (!locationId.HasValue || r.Device.CompanyLocationId == locationId))
            .Where(r => !financial || (r.Payment != null && r.Payment.PaymentStatus == "Paid" && r.Payment.PaidAt != null))
            .Where(r => !from.HasValue || (financial ? r.Payment!.PaidAt >= from.Value.Date.AddHours(-3) : r.CreatedAt >= from.Value.Date.AddHours(-3)))
            .Where(r => !to.HasValue || (financial ? r.Payment!.PaidAt < to.Value.Date.AddDays(1).AddHours(-3) : r.CreatedAt < to.Value.Date.AddDays(1).AddHours(-3)))
            .Include(r => r.Device).ThenInclude(d => d.CompanyLocation)
            .Include(r => r.Device).ThenInclude(d => d.Category)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.Payment).Include(r => r.Invoice)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        ViewBag.BranchOptions = await _db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).ToListAsync();
        ViewBag.SelectedBranch = locationId;
        ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        if (format is "pdf" or "xlsx")
        {
            var name = await _db.Companies.Where(c => c.CompanyId == companyId).Select(c => c.Name).SingleAsync();
            var branch = locationId.HasValue ? await _db.CompanyLocations.Where(l => l.CompanyId == companyId && l.CompanyLocationId == locationId).Select(l => l.Name).FirstOrDefaultAsync() : "All branches";
            if (branch == null) return NotFound();
            var scope = $"{branch} | {(financial ? "Payment date" : "Request date")} | {from?.ToString("yyyy-MM-dd") ?? "Any"} to {to?.ToString("yyyy-MM-dd") ?? "Any"} (Jordan)";
            var insights = await CompanyInsights.Load(_db, companyId.Value, locationId);
            return ExportReport(name, scope, items, insights, format);
        }
        if (download)
        {
            static string Cell(string? value) { value ??= ""; if (value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') || value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@') || value.StartsWith('\t') || value.StartsWith('\r')) value = "'" + value; return "\"" + value.Replace("\"", "\"\"") + "\""; }
            var csv = new System.Text.StringBuilder("Request ID,Device,Branch,Created (Jordan),Paid date (Jordan),Status,Paid JOD\r\n");
            foreach (var r in items) csv.AppendLine(string.Join(",", r.ServiceRequestId.ToString(), Cell(r.Device.Name), Cell(r.Device.CompanyLocation?.Name), r.CreatedAt.AddHours(3).ToString("yyyy-MM-dd"), r.Payment?.PaidAt?.AddHours(3).ToString("yyyy-MM-dd") ?? "", Cell(r.RequestStatus), (r.Payment?.PaymentStatus == "Paid" ? r.Payment.Amount : 0m).ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return File(System.Text.Encoding.UTF8.GetBytes("\uFEFF" + csv.ToString()), "text/csv; charset=utf-8", financial ? "company-expenses.csv" : "company-requests.csv");
        }
        ViewBag.Insights = await CompanyInsights.Load(_db, companyId.Value, locationId);
        ViewBag.CompanyName = await _db.Companies.Where(c => c.CompanyId == companyId).Select(c => c.Name).FirstOrDefaultAsync();
        return View(items);
    }
    private FileContentResult ExportReport(string company, string scope, List<ServiceRequest> items, CompanyInsights insights, string format)
    {
        static decimal Paid(ServiceRequest r) => r.Payment?.PaymentStatus == "Paid" ? r.Payment.Amount : 0m;
        var total = items.Sum(Paid);
        var months = items.Where(r => r.Payment?.PaymentStatus == "Paid" && r.Payment.PaidAt.HasValue)
            .GroupBy(r => r.Payment!.PaidAt!.Value.AddHours(3).ToString("yyyy-MM")).OrderBy(g => g.Key)
            .Select(g => (Month: g.Key, Amount: g.Sum(Paid))).ToList();
        var headings = new[] { "Reference", "Device", "Branch", "Created (Jordan)", "Payment date (Jordan)", "Status", "Paid (JOD)" };
        if (format == "xlsx")
        {
            using var book = new XLWorkbook();
            var summary = book.Worksheets.Add("Summary");
            summary.Cell(1,1).Value = "HOMEmind | Company maintenance report";
            summary.Range("A1:D1").Merge().Style.Font.Bold = true;
            summary.Cell(2,1).Value = company;
            summary.Cell(3,1).Value = scope;
            summary.Cell(5,1).Value = "Selected requests"; summary.Cell(5,2).Value = items.Count;
            summary.Cell(6,1).Value = "Paid for selected requests (JOD)"; summary.Cell(6,2).Value = total;
            summary.Cell(8,1).Value = "Payment month"; summary.Cell(8,2).Value = "Paid (JOD)";
            for(var i=0;i<months.Count;i++) { summary.Cell(i+9,1).Value=months[i].Month; summary.Cell(i+9,2).Value=months[i].Amount; }
            summary.Column(1).Width=42; summary.Column(2).Width=24; summary.Column(2).Style.NumberFormat.Format="#,##0.00";
            var sheet=book.Worksheets.Add("Requests");
            for(int c=0;c<headings.Length;c++) sheet.Cell(1,c+1).Value=headings[c];
            for(int i=0;i<items.Count;i++)
            {
                var r=items[i]; var row=i+2;
                sheet.Cell(row,1).Value="HM-"+r.ServiceRequestId; sheet.Cell(row,2).Value=r.Device.Name;
                sheet.Cell(row,3).Value=r.Device.CompanyLocation?.Name ?? "—";
                sheet.Cell(row,4).Value=r.CreatedAt.AddHours(3).ToString("yyyy-MM-dd");
                sheet.Cell(row,5).Value=r.Payment?.PaidAt?.AddHours(3).ToString("yyyy-MM-dd") ?? "—";
                sheet.Cell(row,6).Value=r.RequestStatus; sheet.Cell(row,7).Value=Paid(r);
            }
            var branches = book.Worksheets.Add("Branches and budgets");
            branches.Cell(1, 1).Value = company + " | Current month branch budgets";
            for (var c = 0; c < 8; c++) branches.Cell(3, c + 1).Value = new[] { "Branch", "Devices", "Open requests", "Paid this month (JOD)", "Monthly budget (JOD)", "Remaining (JOD)", "Completed repairs this month", "Completed services this month" }[c];
            var bRow = 4;
            foreach (var b in insights.Branches) { branches.Cell(bRow,1).Value=b.Name; branches.Cell(bRow,2).Value=b.Devices; branches.Cell(bRow,3).Value=b.Open; branches.Cell(bRow,4).Value=b.Paid; branches.Cell(bRow,7).Value=b.RepairsThisMonth; branches.Cell(bRow,8).Value=b.ServicesThisMonth; if(b.Budget.HasValue){branches.Cell(bRow,5).Value=b.Budget.Value;branches.Cell(bRow,6).Value=b.Budget.Value-b.Paid;} bRow++; }
            var assets = book.Worksheets.Add("Equipment and warranty");
            assets.Cell(1, 1).Value = company + " | Current equipment and lifetime costs";
            for (var c = 0; c < 7; c++) assets.Cell(3, c + 1).Value = new[] { "Device", "Branch", "Completed repairs", "Lifetime paid (JOD)", "Purchase price (JOD)", "Maintenance due", "Warranty end" }[c];
            var aRow = 4;
            foreach (var a in insights.Assets) { assets.Cell(aRow,1).Value=a.Name; assets.Cell(aRow,2).Value=a.Branch; assets.Cell(aRow,3).Value=a.Repairs; assets.Cell(aRow,4).Value=a.Paid; if(a.PurchasePrice.HasValue) assets.Cell(aRow,5).Value=a.PurchasePrice.Value; if(a.Due.HasValue) assets.Cell(aRow,6).Value=a.Due.Value.ToString("yyyy-MM-dd"); if(a.Warranty.HasValue) assets.Cell(aRow,7).Value=a.Warranty.Value.ToString("yyyy-MM-dd"); aRow++; }
            foreach (var snapshot in new[] { branches.Range("A3:H3"), assets.Range("A3:G3") }) { snapshot.Style.Fill.BackgroundColor=XLColor.FromHtml("#123B5D");snapshot.Style.Font.FontColor=XLColor.White;snapshot.Style.Font.Bold=true; }
            branches.Columns().AdjustToContents(); assets.Columns().AdjustToContents(); branches.SheetView.FreezeRows(3); assets.SheetView.FreezeRows(3);
            branches.Range(3,1,Math.Max(3,bRow-1),8).SetAutoFilter(); assets.Range(3,1,Math.Max(3,aRow-1),7).SetAutoFilter();
            summary.Cell(4,1).Value = "Includes selected requests, current monthly branch budgets, current equipment, lifetime costs and warranty dates.";
            foreach(var range in new[] { sheet.Range("A1:G1"), summary.Range("A8:B8") }) { range.Style.Fill.BackgroundColor=XLColor.FromHtml("#123B5D"); range.Style.Font.FontColor=XLColor.White; range.Style.Font.Bold=true; }
            sheet.SheetView.FreezeRows(1); sheet.Range(1,1,Math.Max(1,items.Count+1),7).SetAutoFilter(); sheet.Columns().AdjustToContents(); sheet.Column(7).Style.NumberFormat.Format="#,##0.00";
            using var stream=new MemoryStream(); book.SaveAs(stream);
            return File(stream.ToArray(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","HOMEmind-company-report.xlsx");
        }
        QuestPDF.Settings.License = LicenseType.Community;
        var pdf = Document.Create(doc => doc.Page(page =>
        {
            page.Size(842, 595); page.Margin(30); page.DefaultTextStyle(t=>t.FontSize(10));
            page.Header().Column(col => { col.Item().Text("HOMEmind | Company maintenance report").FontSize(20).Bold().FontColor("#123B5D"); col.Item().Text(company); col.Item().Text(scope); col.Item().Text("Includes selected requests, current branch budgets and equipment warranty snapshots."); });
            page.Content().PaddingVertical(12).Column(col =>
            {
                col.Spacing(8); col.Item().Text($"Selected requests: {items.Count}    |    Paid for selected requests: {total:N2} JOD").FontSize(14).Bold();
                col.Item().Text("Paid costs by payment month").Bold();
                if(months.Count==0) col.Item().Text("No dated payments.");
                var max=months.Count==0 ? 1m : Math.Max(1m,months.Max(m=>m.Amount));
                foreach (var (month, amount) in months) col.Item().Row(row=> { row.ConstantItem(85).Text(month); row.RelativeItem().Height(10).Background("#E6F2F0").Row(bar=> { if(amount>0) bar.RelativeItem((float)amount).Background("#2A9D8F"); if(max-amount>0) bar.RelativeItem((float)(max-amount)); }); row.ConstantItem(90).AlignRight().Text($"{amount:N2} JOD"); });
                col.Item().Text("Branch budgets (current month)").Bold();
                foreach (var b in insights.Branches) col.Item().Text($"{b.Name}: {b.Devices} devices | repairs this month {b.RepairsThisMonth} | paid {b.Paid:N2} JOD | budget {(b.Budget.HasValue ? b.Budget.Value.ToString("N2") : "Not set")} JOD");
                col.Item().Text("Equipment, maintenance and warranty (current snapshot)").Bold();
                foreach (var a in insights.Assets) col.Item().Text($"{a.Name} | {a.Branch} | lifetime paid {a.Paid:N2} JOD | maintenance {a.Due?.ToString("yyyy-MM-dd") ?? "—"} | warranty {a.Warranty?.ToString("yyyy-MM-dd") ?? "—"}");
                col.Item().Table(table=>
                {
                    table.ColumnsDefinition(c=> { c.ConstantColumn(55); c.RelativeColumn(2); c.RelativeColumn(); c.ConstantColumn(83); c.ConstantColumn(83); c.RelativeColumn(); c.ConstantColumn(70); });
                    table.Header(h=> { foreach(var label in headings) h.Cell().Background("#123B5D").Padding(5).Text(label).FontColor("#FFFFFF").Bold(); });
                    foreach(var r in items) foreach(var v in new[]{ "HM-"+r.ServiceRequestId,r.Device.Name,r.Device.CompanyLocation?.Name ?? "—",r.CreatedAt.AddHours(3).ToString("yyyy-MM-dd"),r.Payment?.PaidAt?.AddHours(3).ToString("yyyy-MM-dd") ?? "—",r.RequestStatus,Paid(r).ToString("N2") })
                        table.Cell().BorderBottom(1).BorderColor("#DDE9EC").Padding(5).Text(v);
                });
            });
            page.Footer().AlignRight().Text(t=> { t.Span("Page "); t.CurrentPageNumber(); });
        })).GeneratePdf();
        return File(pdf,"application/pdf","HOMEmind-company-report.pdf");
    }
}
