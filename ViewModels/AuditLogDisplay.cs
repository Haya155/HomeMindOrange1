using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HomeMindOrange1.ViewModels;

// Presentation only: the stored event codes and timestamps remain unchanged.
public static class AuditLogDisplay
{
    public static string Action(string code, bool ar) => code switch
    {
        "CategoryCreated" => ar ? "إضافة فئة" : "Category created",
        "CategoryUpdated" => ar ? "تعديل فئة" : "Category updated",
        "CategoryDeleted" => ar ? "حذف فئة" : "Category deleted",
        "TechnicianApproved" => ar ? "قبول فني" : "Technician approved",
        "TechnicianRejected" => ar ? "رفض فني" : "Technician rejected",
        "AgentApproved" => ar ? "قبول وكيل" : "Agent approved",
        "AgentRejected" => ar ? "رفض وكيل" : "Agent rejected",
        "BusinessApproved" => ar ? "اعتماد منشأة" : "Business approved",
        "BusinessRejected" => ar ? "رفض منشأة" : "Business rejected",
        "RequestCancelled" => ar ? "إلغاء طلب" : "Request cancelled",
        "ReportResolved" => ar ? "حل شكوى" : "Report resolved",
        "PlanUpdated" => ar ? "تعديل خطة" : "Plan updated",
        "SubscriptionActivated" => ar ? "تفعيل اشتراك" : "Subscription activated",
        "SubscriptionDeactivated" => ar ? "إيقاف اشتراك" : "Subscription deactivated",
        "SubscriptionExtended" => ar ? "تمديد اشتراك" : "Subscription extended",
        "UserSuspended" => ar ? "تعليق حساب" : "User suspended",
        "UserReactivated" => ar ? "إعادة تفعيل حساب" : "User reactivated",
        "ContactMessageOpened" => ar ? "فتح رسالة تواصل" : "Contact message opened",
        "ContactReplyRecorded" => ar ? "تسجيل محاولة رد" : "Reply attempt recorded",
        "ContactReplySent" => ar ? "إرسال رد" : "Contact reply sent",
        "ContactReplyNotConfirmed" => ar ? "إرسال الرد غير مؤكد" : "Contact reply not confirmed",
        "AdminProfileUpdated" => ar ? "تعديل ملف الأدمن" : "Admin profile updated",
        "AdminPasswordChanged" => ar ? "تغيير كلمة مرور الأدمن" : "Admin password changed",
        _ => SplitCode(code)
    };

    public static string Entity(string code, bool ar) => code switch
    {
        "User" => ar ? "حساب مستخدم" : "User account",
        "Category" => ar ? "فئة" : "Category",
        "Technician" => ar ? "فني" : "Technician",
        "ServiceCenter" => ar ? "وكيل صيانة" : "Service center",
        "Company" => ar ? "شركة" : "Company",
        "ServiceRequest" => ar ? "طلب خدمة" : "Service request",
        "ProviderPlan" => ar ? "خطة اشتراك" : "Provider plan",
        "ProviderSubscription" => ar ? "اشتراك" : "Provider subscription",
        "ContactMessage" => ar ? "رسالة تواصل" : "Contact message",
        _ => SplitCode(code)
    };

    public static string UtcIso(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    public static string DisplayTime(DateTime value, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), zone)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public static string FormatValues(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "—";
        try
        {
            using var document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (JsonException) { return json; }
    }

    private static string SplitCode(string code) => Regex.Replace(code, "([a-z0-9])([A-Z])", "$1 $2");
}
