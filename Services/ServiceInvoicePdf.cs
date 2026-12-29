using HomeMindOrange1.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;
using System.Globalization;

namespace HomeMindOrange1.Services;

public static class ServiceInvoicePdf
{
    private static readonly object FontLock = new();
    private static bool fontReady;
    private static string Money(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture) + " JOD";
    internal static void EnsureFonts(IWebHostEnvironment environment)
    {
        lock (FontLock)
        {
            if (!fontReady)
            {
                using var font = File.OpenRead(Path.Combine(environment.WebRootPath, "fonts", "invoices", "DejaVuSans.ttf"));
                FontManager.RegisterFontFromStream(font);
                using var bold = File.OpenRead(Path.Combine(environment.WebRootPath, "fonts", "invoices", "DejaVuSans-Bold.ttf"));
                FontManager.RegisterFontFromStream(bold);
                fontReady = true;
            }
        }
    }
    public static byte[] Generate(ServiceRequest request, IWebHostEnvironment environment, bool receipt = false)
    {
        EnsureFonts(environment);
        QuestPDF.Settings.License = LicenseType.Community;
        var invoice = request.Invoice ?? throw new InvalidOperationException("Invoice required.");
        var paid = request.Payment?.PaymentStatus == "Paid";
        if (receipt && (!paid || (invoice.CustomerSignedAt.HasValue && request.RequestStatus != "Completed"))) throw new InvalidOperationException("A receipt requires confirmed payment.");
        return Document.Create(document => document.Page(page =>
        {
            page.Size(595, 842); page.Margin(32);
            page.DefaultTextStyle(t => t.FontFamily("DejaVu Sans").FontSize(10));
            page.Header().Column(col =>
            {
                col.Item().Text("HOMEmind | " + (receipt ? "Payment receipt" : "Service invoice")).FontSize(20).Bold().FontColor("#123B5D");
                col.Item().Text($"Invoice #{invoice.ServiceInvoiceId} | Request HM-{request.ServiceRequestId}");
            });
            page.Content().PaddingVertical(18).Column(col =>
            {
                col.Spacing(10);
                col.Item().Text($"Issued: {invoice.CreatedAt.AddHours(3):yyyy-MM-dd HH:mm} (Jordan)");
                col.Item().Text("Customer / العميل").Bold();
                AddText(col.Item(), request.User.FullName);
                col.Item().Text("Service provider / مقدم الخدمة").Bold();
                AddText(col.Item(), request.Technician?.User?.FullName ?? request.ServiceCenter?.Name ?? "—");
                col.Item().Text("Device / الجهاز").Bold();
                AddText(col.Item(), request.Device.Name + " | " + (request.Device.Manufacturer?.Name ?? "") + " | " + request.ServiceType);
                if (!string.IsNullOrWhiteSpace(invoice.Notes))
                {
                    col.Item().Text("Work details / تفاصيل العمل").Bold();
                    AddText(col.Item(), invoice.Notes);
                }
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(5); c.RelativeColumn(); c.RelativeColumn(2); c.RelativeColumn(2); });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { "Description", "Qty", "Unit / JOD", "Total / JOD" })
                            header.Cell().Background("#123B5D").Padding(5).Text(title).FontColor("#FFFFFF").Bold();
                    });
                    foreach (var item in invoice.Items.OrderBy(i => i.ServiceInvoiceItemId))
                    {
                        AddText(table.Cell().Padding(5), item.Description);
                        table.Cell().Padding(5).Text(item.Quantity.ToString(CultureInfo.InvariantCulture));
                        table.Cell().Padding(5).Text(item.UnitPrice.ToString("F2", CultureInfo.InvariantCulture));
                        table.Cell().Padding(5).Text((item.Quantity * item.UnitPrice).ToString("F2", CultureInfo.InvariantCulture));
                    }
                });
                col.Item().Text("Invoice total: " + Money(invoice.TotalAmount)).Bold().FontSize(14);
                col.Item().Text("Payment status: " + (paid ? "PAID" : request.Payment?.PaymentMethod == "Cash" ? "Cash reported — awaiting receipt confirmation" : "UNPAID"));
                col.Item().Text("Invoice status: " + (request.RequestStatus == "Completed" ? "Finalized" : "Not finalized"));
                if (invoice.CustomerSignedAt.HasValue)
                    AddText(col.Item(), $"Customer signature: {invoice.CustomerSignature} | {invoice.CustomerSignedAt.Value.AddHours(3):yyyy-MM-dd HH:mm}");
                if (invoice.TechnicianSignedAt.HasValue)
                    AddText(col.Item(), $"Technician signature: {invoice.TechnicianSignature} | {invoice.TechnicianSignedAt.Value.AddHours(3):yyyy-MM-dd HH:mm}");
                if (paid)
                {
                    col.Item().Text($"Received: {Money(request.Payment!.Amount)} | {request.Payment.PaymentMethod}");
                    col.Item().Text($"Payment reference: {request.Payment.PaymentId} | {request.Payment.PaidAt?.AddHours(3):yyyy-MM-dd HH:mm} (Jordan)");
                }
                else col.Item().Text("This invoice is not proof of payment. A payment receipt is available after payment is confirmed.").FontColor("#6B7280");
            });
            page.Footer().AlignCenter().Text(t => { t.Span("HOMEmind | HM-" + request.ServiceRequestId + " | "); t.CurrentPageNumber(); });
        })).GeneratePdf();
    }
    private static void AddText(IContainer container, string value)
    {
        if (value.Any(c => c >= '\u0600' && c <= '\u06ff')) container.ContentFromRightToLeft().Text(value);
        else container.Text(value);
    }
}
