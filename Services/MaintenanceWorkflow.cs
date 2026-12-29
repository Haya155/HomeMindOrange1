using HomeMindOrange1.Models;

namespace HomeMindOrange1.Services;

public static class MaintenanceWorkflow
{
    public static string Stage(ServiceRequest r, ServiceEstimate? estimate = null)
    {
        var current = estimate ?? r.Estimates.OrderByDescending(e => e.ServiceEstimateId).FirstOrDefault();
        if (r.RequestStatus == "Assigned" && current?.Status == "Approved") return "EstimateApproved";
        if (r.RequestStatus == "Assigned" && current?.Status == "Rejected") return "EstimateRejected";
        if (r.RequestStatus == "Assigned" && r.ServiceCenterId.HasValue && r.WarrantyStatus == "UnderWarranty") return "WarrantyAssigned";
        if (r.RequestStatus == "AwaitingPayment" && r.Payment?.PaymentStatus == "Paid") return "AwaitingTechnicianSignature";
        if (r.RequestStatus == "AwaitingPayment" && r.Payment?.PaymentMethod == "Cash" && r.Payment.PaymentStatus == "Pending") return "AwaitingCashConfirmation";
        return r.RequestStatus;
    }
    public static string Version(ServiceRequest r, ServiceEstimate? e = null) =>
        $"{r.RequestStatus}|{(e ?? r.Estimates.OrderByDescending(x => x.ServiceEstimateId).FirstOrDefault())?.Status}|{r.Invoice?.ServiceInvoiceId}|{r.Payment?.PaymentStatus}|{r.Invoice?.CustomerSignedAt}|{r.Invoice?.TechnicianSignedAt}|{r.StatusHistory.Count}";
    public static string Tone(string stage) => stage switch
    {
        "Completed" => "done", "Rejected" or "Cancelled" or "EstimateRejected" or "Escalated" => "closed",
        "WaitingApproval" or "AwaitingPayment" or "AwaitingCashConfirmation" or "AwaitingTechnicianSignature" => "waiting",
        "InProgress" or "RepairStarted" => "repair", _ => "pending"
    };
    public static string Label(string? stage, bool ar) => stage switch
    {
        "Pending" => ar ? "بانتظار قبول الفني" : "Awaiting technician acceptance",
        "Assigned" => ar ? "مقبول — بانتظار الفحص والتقدير" : "Accepted — inspection and estimate pending",
        "WaitingApproval" => ar ? "بانتظار الموافقة على التقدير" : "Awaiting estimate approval",
        "EstimateApproved" => ar ? "التقدير موافق عليه — بانتظار بدء الإصلاح" : "Estimate approved — awaiting repair",
        "EstimateRejected" => ar ? "التقدير مرفوض — بانتظار التعديل" : "Estimate rejected — awaiting revision",
        "InProgress" or "RepairStarted" => ar ? "الإصلاح جارٍ" : "Repair in progress",
        "AwaitingPayment" => ar ? "انتهى الإصلاح — بانتظار تأكيد الدفع" : "Repair finished — awaiting payment confirmation",
        "WarrantyAssigned" => ar ? "تم التعيين — بانتظار بدء الصيانة" : "Assigned — awaiting warranty service",
        "AwaitingTechnicianSignature" => ar ? "تم الدفع — بانتظار توقيع الفني" : "Payment verified — awaiting technician signature",
        "AwaitingCashConfirmation" => ar ? "بانتظار تأكيد الاستلام وتوقيع الفني" : "Awaiting technician cash confirmation",
        "Completed" => ar ? "مكتمل" : "Completed",
        "Paid" => ar ? "مدفوع" : "Paid",
        "Unpaid" => ar ? "غير مدفوع" : "Unpaid",
        "Cancelled" => ar ? "ملغى" : "Cancelled",
        "Rejected" => ar ? "رفضه الفني" : "Declined by technician",
        "Escalated" => ar ? "تم التصعيد" : "Escalated",
        "EstimateRejectedEvent" => ar ? "رفض التقدير" : "Estimate rejected",
        "OnTheWay" => ar ? "الفني في الطريق (تحديث سابق)" : "On the way (earlier update)",
        "Arrived" => ar ? "وصول الفني (تحديث سابق)" : "Arrived (earlier update)",
        _ => stage ?? "—"
    };
}
