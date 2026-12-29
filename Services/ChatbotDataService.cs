using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;
namespace HomeMindOrange1.Services;
public sealed class ChatbotDataService(ApplicationDbContext db, AISubscriptionService subscriptions)
{
    private static string Local(string en, string ar) => System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? ar : en;
    // Read-only, role-scoped data. Never send customer identities to the AI.
    public async Task<string?> WorkAnswerAsync(string question, string RoleName, string UserId)
    {
        if (RoleName == "Individual") return await IndividualAnswerAsync(question, UserId);
        if (RoleName == "Company") return await CompanyAnswerAsync(question, UserId);
        var q = question.Trim().ToLowerInvariant().TrimEnd('?', '؟', '.');
        bool Has(params string[] terms) => terms.Any(term => q.Contains(term));
        bool ar = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
        string T(string en, string arabic) => ar ? arabic : en;
        var requests = db.ServiceRequests.AsNoTracking();
        if (RoleName == "Technician") requests = requests.Where(r => r.Technician != null && r.Technician.UserId == UserId);
        if (RoleName == "ServiceCenter") requests = requests.Where(r => r.ServiceCenter != null && r.ServiceCenter.UserId == UserId);
        var today = JordanTime.Today;
        var month = new DateTime(today.Year, today.Month, 1);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var monthUtc = TimeZoneInfo.ConvertTimeToUtc(month, zone);
        var nextMonthUtc = TimeZoneInfo.ConvertTimeToUtc(month.AddMonths(1), zone);
        string Status(string value) => ar ? value switch {
            "Pending" => "قيد الانتظار", "Assigned" => "تم التعيين", "WaitingApproval" => "بانتظار الموافقة",
            "InProgress" => "قيد التنفيذ", "Completed" => "مكتمل", "Rejected" => "مرفوض", "Cancelled" => "ملغى",
            "RepairStarted" => "بدأ الإصلاح", "OnTheWay" => "في الطريق", _ => "حالة أخرى" } : value;
        if (RoleName == "Technician" && Has("appointments", "schedule", "مواعيد", "جدولي"))
        {
            var rows = await requests.Where(r => r.PreferredDate >= today && r.PreferredDate < today.AddDays(1) && r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected").OrderBy(r => r.PreferredTime).Select(r => new {r.ServiceRequestId, r.PreferredTime, r.RequestStatus}).Take(30).ToListAsync();
            return T("Today's appointments", "مواعيد اليوم") + "\n" + (rows.Count == 0 ? T("No appointments.", "لا توجد مواعيد.") : string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId}: {r.PreferredTime} — {Status(r.RequestStatus)}")));
        }
        if (Has("pending requests", "waiting for approval", "active repairs", "الطلبات الجديدة", "بانتظار الموافقة", "الإصلاحات النشطة"))
        {
            var status = Has("approval", "الموافقة") ? "WaitingApproval" : Has("active", "النشطة") ? "InProgress" : "Pending";
            var rows = await requests.Where(r => r.RequestStatus == status).OrderByDescending(r => r.CreatedAt).Select(r => new {r.ServiceRequestId, r.ProblemTitle}).Take(20).ToListAsync();
            return T("Matching requests", "الطلبات المطابقة") + "\n" + (rows.Count == 0 ? T("No matching requests.", "لا توجد طلبات مطابقة.") : string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId}: {r.ProblemTitle.Replace("\n", " ").Replace("\r", " ")}")));
        }
        if (RoleName == "Admin" && Has("contact messages", "رسائل التواصل"))
            return T("Contact messages", "رسائل التواصل") + "\n" +
                T("Total: ", "الإجمالي: ") + await db.ContactMessages.CountAsync() + "\n" +
                T("Unread: ", "غير مقروءة: ") + await db.ContactMessages.CountAsync(m => !m.IsRead);
        if (RoleName == "Admin" && Has("audit log", "سجل التدقيق"))
        {
            var from = TimeZoneInfo.ConvertTimeToUtc(today, zone);
            var until = TimeZoneInfo.ConvertTimeToUtc(today.AddDays(1), zone);
            var events = db.AuditLogs.AsNoTracking().Where(a => a.CreatedAt >= from && a.CreatedAt < until);
            return T("Audit log (today, Jordan time)", "سجل التدقيق (اليوم بتوقيت الأردن)") + "\n" +
                T("Total: ", "الإجمالي: ") + await events.CountAsync() + "\n" +
                T("Successful: ", "ناجحة: ") + await events.CountAsync(a => a.IsSuccessful) + "\n" +
                T("Unsuccessful: ", "غير ناجحة: ") + await events.CountAsync(a => !a.IsSuccessful);
        }
        if (RoleName == "Admin" && Has("ai subscription", "اشتراكات الذكاء الاصطناعي"))
            return await AdminAiSummaryAsync(monthUtc, nextMonthUtc);
        if (Has("subscription", "اشتراك"))
        {
            var subs = db.ProviderSubscriptions.AsNoTracking();
            if (RoleName == "Admin") {
                var now = DateTime.UtcNow;
                var active = subs.Where(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil >= now || s.TrialEndDate >= now));
                return T("Subscription summary", "ملخص الاشتراكات") + "\n" + T("Active provider/company subscriptions: ", "اشتراكات مقدمي الخدمة والشركات النشطة: ") + await active.CountAsync() + "\n" + T("Expiring within 7 days: ", "تنتهي خلال سبعة أيام: ") + await active.CountAsync(s => (s.PaidUntil ?? s.TrialEndDate) <= now.AddDays(7)) + "\n\n" + await AdminAiSummaryAsync(monthUtc, nextMonthUtc);
            }
            subs = RoleName == "Technician" ? subs.Where(s => s.Technician != null && s.Technician.UserId == UserId) : subs.Where(s => s.ServiceCenter != null && s.ServiceCenter.UserId == UserId);
            var sub = await subs.Include(s => s.Plan).OrderByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return sub == null ? T("No subscription found.", "لا يوجد اشتراك.") : T("Provider subscription", "اشتراك مقدم الخدمة") + "\n" + T("Plan: ", "الخطة: ") + sub.Plan.Name + "\n" + T("Status: ", "الحالة: ") + (sub.IsActive && sub.Plan.IsActive && (sub.PaidUntil ?? sub.TrialEndDate) >= DateTime.UtcNow ? T("Active", "نشط") : T("Expired or inactive", "منتهٍ أو غير نشط")) + "\n" + T("Expiry: ", "تاريخ الانتهاء: ") + (sub.PaidUntil ?? sub.TrialEndDate).ToString("yyyy-MM-dd");
        }
        if (Has("performance", "monthly report", "أداء", "تقرير شهري"))
        {
            var rows = await requests.Where(r => r.CreatedAt >= monthUtc && r.CreatedAt < nextMonthUtc).GroupBy(r => r.RequestStatus).Select(g => new {Status = g.Key, Count = g.Count()}).ToListAsync();
            var paid = RoleName == "Technician" ? await requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid" && r.Payment.PaidAt >= monthUtc && r.Payment.PaidAt < nextMonthUtc).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0 : 0;
            return T("Requests created this month", "الطلبات المنشأة هذا الشهر") + "\n" + T("Total: ", "المجموع: ") + rows.Sum(r => r.Count) + "\n" + string.Join("\n", rows.Select(r => Status(r.Status) + ": " + r.Count)) + (RoleName == "Technician" ? "\n" + T("Confirmed payments this month: ", "المدفوعات المؤكدة هذا الشهر: ") + paid.ToString("0.00") + T(" JOD", " دينار") : "");
        }
        if (Has("my requests", "طلبات الخدمة", "warranty requests", "طلبات الكفالة", "platform requests", "طلبات المنصة"))
        {
            if (Has("warranty requests", "طلبات الكفالة")) requests = requests.Where(r => r.WarrantyClaim != null);
            var rows = await requests.GroupBy(r => r.RequestStatus).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            return T("Request summary", "ملخص الطلبات") + "\n" + T("Total: ", "المجموع: ") + rows.Sum(r => r.Count) + "\n" + string.Join("\n", rows.Select(r => Status(r.Status) + ": " + r.Count));
        }
        if (RoleName == "Technician" && (Has("earnings", "earn this month", "أرباح", "دخل")))
        {
            var HasMonth = Has("month", "شهر");
            var total = await requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid" && (!HasMonth || (r.Payment.PaidAt >= monthUtc && r.Payment.PaidAt < nextMonthUtc))).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0;
            return T("Total confirmed service payments: ", "إجمالي مدفوعات الخدمات المؤكدة: ") + total.ToString("0.00") + T(" JOD", " دينار");
        }
        if (RoleName == "ServiceCenter" && (Has("my technicians", "available technicians", "فنيو المركز", "الفنيين المتاحين")))
        {
            var staff = db.Technicians.Where(t => t.ServiceCenter != null && t.ServiceCenter.UserId == UserId);
            return T("Total technicians: ", "عدد الفنيين: ") + await staff.CountAsync() + "\n" + T("Available: ", "المتاحون: ") + await staff.CountAsync(t => t.IsAvailable);
        }
        if (RoleName == "Admin" && (Has("platform users", "registered users", "مستخدمو المنصة")))
            return T("Registered accounts: ", "الحسابات المسجلة: ") + await db.Users.CountAsync();
        if (RoleName == "Admin" && (Has("pending verifications", "pending approvals", "طلبات التحقق")))
            return T("Service centers awaiting verification: ", "المراكز بانتظار التحقق: ") + await db.ServiceCenters.CountAsync(c => c.RequiresVerification && !c.IsApproved && !c.IsRejected) + "\n" + T("Companies awaiting verification: ", "الشركات بانتظار التحقق: ") + await db.Companies.CountAsync(c => c.RequiresVerification && !c.IsApproved && !c.IsRejected);
        if (Has("my reviews", "latest reviews", "تقييماتي", "التقييمات"))
        {
            var reviews = requests.Where(r => r.Review != null);
            var count = await reviews.CountAsync();
            var average = await reviews.AverageAsync(r => (double?)r.Review!.Rating);
            return T("Reviews: ", "عدد التقييمات: ") + count + "\n" + (average.HasValue ? T("Average: ", "المتوسط: ") + average.Value.ToString("0.0") + "/5" : T("No ratings yet.", "لا توجد تقييمات بعد."));
        }
        return null;
    }

    private async Task<string> AdminAiSummaryAsync(DateTime monthFrom, DateTime monthTo)
    {
        var now = DateTime.UtcNow;
        var plan = await db.AIPlans.AsNoTracking().SingleOrDefaultAsync(p => p.IsPremium);
        var completedOrders = db.SubscriptionTransactions.AsNoTracking().Where(t => t.Kind == "AI" && t.State == "Completed" && t.CreatedAt >= monthFrom && t.CreatedAt < monthTo);
        var paid = await db.AISubscriptions.CountAsync(s => s.PaidUntil > now);
        var trials = await db.AISubscriptions.CountAsync(s => (s.PaidUntil == null || s.PaidUntil <= now) && s.TrialEndDate > now);
        var total = await completedOrders.SumAsync(t => (decimal?)t.Amount) ?? 0;
        return Local("AI subscriptions", "اشتراكات الذكاء الاصطناعي") + "\n" +
            (plan == null ? Local("Premium plan not found.", "الباقة المميزة غير موجودة.") : Local("Monthly price: ", "السعر الشهري: ") + plan.MonthlyPrice.ToString("0.00") + " JOD") + "\n" +
            Local("Active paid: ", "مدفوعة ونشطة: ") + paid + "\n" +
            Local("Active trials: ", "تجارب نشطة: ") + trials + "\n" +
            Local("Completed AI orders created this month: ", "طلبات اشتراك AI المكتملة والمنشأة هذا الشهر: ") + await completedOrders.CountAsync() + "\n" +
            Local("Revenue by order creation date: ", "الإيراد حسب تاريخ إنشاء طلب الاشتراك: ") + total.ToString("0.00") + " JOD";
    }

    private async Task<string?> IndividualAnswerAsync(string question, string UserId)
    {
        var q = question.ToLowerInvariant();
        bool Has(params string[] terms) => terms.Any(q.Contains);
        bool ar = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
        string T(string en, string arabic) => ar ? arabic : en;
        var devices = db.Devices.AsNoTracking().Where(d => d.UserId == UserId && d.CompanyId == null);
        var requests = db.ServiceRequests.AsNoTracking().Where(r => r.UserId == UserId && r.Device.UserId == UserId && r.Device.CompanyId == null);
        if (q is "total confirmed service payments" or "confirmed service payments this month")
            return await ConfirmedPaymentsAsync(requests, q.EndsWith("this month", StringComparison.Ordinal));
        if (Has("subscription", "quota", "اشتراك", "رصيد"))
            return await AiAccountStatusAsync(UserId);
        if (Has("invoice", "فاتورة", "فواتير")) {
            var rows = await requests.Where(r => r.Invoice != null && (r.Payment == null || r.Payment.PaymentStatus != "Paid")).Select(r => new { r.ServiceRequestId, r.Invoice!.TotalAmount }).OrderByDescending(r => r.ServiceRequestId).Take(20).ToListAsync();
            return T("Unpaid invoices (latest 20)", "الفواتير غير المدفوعة (آخر 20)") + "\n" + string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId}: {r.TotalAmount:0.00} JOD")) + (rows.Count == 0 ? T("No matching records.", "لا توجد سجلات مطابقة.") : "");
        }
        if (Has("request", "tracking", "طلب", "تتبع")) {
            var rows = await requests.OrderByDescending(r => r.CreatedAt).Select(r => new { r.ServiceRequestId, r.RequestStatus, r.Device.Name }).Take(20).ToListAsync();
            return T("Latest service requests", "آخر طلبات الخدمة") + "\n" + string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId} — {r.Name} — {StatusText(r.RequestStatus)}")) + (rows.Count == 0 ? T("No matching records.", "لا توجد سجلات مطابقة.") : "");
        }
        if (Has("device", "equipment", "warranty", "جهاز", "أجهزة", "اجهزة", "ضمان", "كفالة")) {
            var rows = await devices.OrderBy(d => d.DeviceId).Select(d => new { d.Name, d.WarrantyEndDate }).Take(30).ToListAsync();
            return T("Devices and warranties (first 30)", "الأجهزة والضمانات (أول 30)") + "\n" + string.Join("\n", rows.Select(d => d.Name + " — " + (d.WarrantyEndDate?.ToString("yyyy-MM-dd") ?? T("Unknown", "غير معروف")))) + (rows.Count == 0 ? T("No matching records.", "لا توجد سجلات مطابقة.") : "");
        }
        return null;
    }

    // One payment per service request; sum the confirmed Payment.Amount, never invoice totals or AI subscription orders.
    private async Task<string> ConfirmedPaymentsAsync(IQueryable<ServiceRequest> requests, bool thisMonth)
    {
        var paid = requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid");
        if (thisMonth)
        {
            var today = JordanTime.Today;
            var first = new DateTime(today.Year, today.Month, 1);
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
            var from = TimeZoneInfo.ConvertTimeToUtc(first, zone);
            var until = TimeZoneInfo.ConvertTimeToUtc(first.AddMonths(1), zone);
            paid = paid.Where(r => r.Payment!.PaidAt >= from && r.Payment.PaidAt < until);
        }
        var count = await paid.CountAsync();
        var amount = await paid.SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0m;
        return (thisMonth ? Local("Confirmed service payments this month", "مدفوعات الصيانة المؤكدة هذا الشهر") : Local("Total confirmed service payments (all time)", "إجمالي مدفوعات الصيانة المؤكدة (كافة الفترات)")) + "\n" +
            Local("Total paid: ", "المبلغ المدفوع: ") + amount.ToString("0.00") + Local(" JOD", " د.أ") + "\n" +
            Local("Paid requests: ", "عدد الطلبات المدفوعة: ") + count + "\n" +
            Local("Only confirmed maintenance payments are included; subscriptions and outstanding invoices are excluded.", "يشمل مدفوعات الصيانة المؤكدة فقط، ولا يشمل الاشتراكات أو الفواتير غير المدفوعة.");
    }

    private async Task<string> AiAccountStatusAsync(string userId)
    {
        var status = await subscriptions.GetStatusAsync(userId);
        var plan = await db.AIPlans.AsNoTracking().SingleOrDefaultAsync(p => p.IsPremium);
        return AiStatusText(status) + (plan == null ? "" : "\n" + Local("Premium monthly price: ", "سعر الباقة المميزة شهرياً: ") + plan.MonthlyPrice.ToString("0.00") + Local(" JOD", " د.أ"));
    }

    private async Task<string> CompanySubscriptionTextAsync(int companyId)
    {
        var now = DateTime.UtcNow;
        var sub = await db.ProviderSubscriptions.AsNoTracking().Include(s => s.Plan)
            .Where(s => s.CompanyId == companyId && s.Plan.ProviderType == "Company")
            .OrderByDescending(s => s.IsActive && s.Plan.IsActive && s.StartDate <= now && (s.TrialEndDate >= now || s.PaidUntil >= now))
            .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
        var plan = sub?.Plan ?? await db.ProviderPlans.AsNoTracking().Where(p => p.IsActive && p.ProviderType == "Company").OrderBy(p => p.ProviderPlanId).FirstOrDefaultAsync();
        var active = sub != null && sub.IsActive && sub.Plan.IsActive && sub.StartDate <= now && (sub.TrialEndDate >= now || sub.PaidUntil >= now);
        var state = sub == null ? Local("No subscription", "لا يوجد اشتراك") : !active ? Local("Inactive or expired", "غير نشط أو منتهٍ") :
            sub.PaidUntil.HasValue && sub.PaidUntil.Value >= now ? Local("Paid and active", "مدفوع ونشط") : Local("Active trial", "تجربة نشطة");
        DateTime? expiry = sub == null ? null : sub.PaidUntil.HasValue && sub.PaidUntil.Value > sub.TrialEndDate ? sub.PaidUntil : sub.TrialEndDate;
        return Local("Company subscription", "اشتراك الشركة") + "\n" +
            Local("Workspace access for branches, equipment, maintenance requests and reports.", "للوصول إلى إدارة الفروع والأجهزة وطلبات الصيانة والتقارير.") + "\n" +
            Local("Status: ", "الحالة: ") + state +
            (plan == null ? "" : "\n" + Local("Monthly plan price: ", "سعر الباقة شهرياً: ") + plan.MonthlyPrice.ToString("0.00") + " " + (plan.Currency == "JOD" ? Local("JOD", "د.أ") : plan.Currency)) +
            (expiry.HasValue ? "\n" + Local("Expiry: ", "الانتهاء: ") + expiry.Value.AddHours(3).ToString("yyyy-MM-dd") : "");
    }

    private static string AiStatusText(AIEntitlement status) => Local("AI subscription", "اشتراك الذكاء الاصطناعي") + "\n" +
        Local("Plan: ", "الباقة: ") + (status.IsPremium ? Local("Premium", "مميزة") : status.TrialAvailable ? Local("Trial available", "تجربة متاحة") : status.IsTrial ? Local("Trial", "تجربة") : Local("Free", "مجانية")) + "\n" +
        Local("Daily limit: ", "الحد اليومي: ") + status.DailyLimit + "\n" + Local("Used today: ", "المستخدم اليوم: ") + status.UsedToday + "\n" + Local("Remaining: ", "المتبقي: ") + status.Remaining + "\n" +
        Local("Resets at midnight (Jordan time).", "يتجدد عند منتصف الليل بتوقيت الأردن.") +
        (status.IsPremium && status.PaidUntil.HasValue ? "\n" + Local("Paid until: ", "مدفوع حتى: ") + status.PaidUntil.Value.AddHours(3).ToString("yyyy-MM-dd HH:mm") : status.IsTrial && status.TrialEndDate.HasValue ? "\n" + Local("Trial ends: ", "انتهاء التجربة: ") + status.TrialEndDate.Value.AddHours(3).ToString("yyyy-MM-dd HH:mm") : "");

    private async Task<string?> CompanyAnswerAsync(string question, string UserId)
    {
        var q = question.Trim().ToLowerInvariant().TrimEnd('?', '؟', '.');
        bool Has(params string[] terms) => terms.Any(q.Contains);
        bool ar = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
        string T(string en, string arabic) => ar ? arabic : en;
        var companyId = await db.Companies.Where(c => c.UserId == UserId).Select(c => (int?)c.CompanyId).SingleOrDefaultAsync();
        if (!companyId.HasValue) return Local("No company account found.", "لا يوجد حساب شركة مرتبط.");
        var id = companyId.Value;
        var devices = db.Devices.AsNoTracking().Where(d => d.CompanyId == id);
        var requests = db.ServiceRequests.AsNoTracking().Where(r => r.Device.CompanyId == id);
        var today = JordanTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var month = TimeZoneInfo.ConvertTimeToUtc(monthStart, zone);
        var nextMonth = TimeZoneInfo.ConvertTimeToUtc(monthStart.AddMonths(1), zone);
        var paid = requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid");
        
        string Date(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? T("Unknown", "غير معروف");
        string List(IEnumerable<string> items) { var a = items.Take(31).ToList(); return a.Count == 0 ? T("No matching records.", "لا توجد سجلات مطابقة.") : string.Join("\n", a.Take(30)) + (a.Count > 30 ? "\n" + T("More records on the details page.", "المزيد في صفحة التفاصيل.") : ""); }
        string Money(decimal value) => value.ToString("0.00") + T(" JOD", " دينار");
        if (q == "compare company and ai subscriptions")
            return T("Company and AI subscriptions are separate", "اشتراك الشركة واشتراك الذكاء الاصطناعي منفصلان") + "\n\n" +
                await CompanySubscriptionTextAsync(id) + "\n\n" +
                T("AI is for smart diagnosis, AI message allowances and advanced AI features; it does not replace the company subscription.", "اشتراك AI يخص التشخيص الذكي وحدود الرسائل والميزات المتقدمة، ولا يغني عن اشتراك الشركة.") + "\n" +
                await AiAccountStatusAsync(UserId);
        if (Has("ai quota", "ai subscription", "اشتراك الذكاء الاصطناعي", "رصيد الذكاء الاصطناعي")) return await AiAccountStatusAsync(UserId);
        if (Has("subscription", "اشتراك")) return await CompanySubscriptionTextAsync(id);
        if (q is "total confirmed service payments" or "confirmed service payments this month")
            return await ConfirmedPaymentsAsync(requests, q.EndsWith("this month", StringComparison.Ordinal));
        if (q == "branch costs this month")
        {
            var monthlyPaid = paid.Where(r => r.Payment!.PaidAt >= month && r.Payment.PaidAt < nextMonth);
            var branches = db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == id);
            var rowsByBranch = await branches.Select(l => new { l.Name, Total = monthlyPaid.Where(r => r.Device.CompanyLocationId == l.CompanyLocationId).Sum(r => (decimal?)r.Payment!.Amount) ?? 0 })
                .OrderByDescending(l => l.Total).ThenBy(l => l.Name).Take(31).ToListAsync();
            var unassigned = await monthlyPaid.Where(r => r.Device.CompanyLocationId == null).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0;
            return T("Confirmed branch payments this month (current equipment assignment)", "مدفوعات الفروع المؤكدة هذا الشهر (حسب ارتباط الأجهزة الحالي)") + "\n" +
                List(rowsByBranch.Select(l => l.Name + " — " + Money(l.Total))) + "\n" + T("Unassigned equipment: ", "الأجهزة غير المرتبطة بفرع: ") + Money(unassigned);
        }
        if (Has("warranty", "كفالة", "كفالات", "الكفالة")) {
            var deviceRows = await devices.OrderBy(d => d.Name).ToListAsync();
            var expired = deviceRows.Where(d => d.WarrantyEndDate.HasValue && d.WarrantyEndDate.Value.Date < today).ToList();
            return T("Warranty overview", "ملخص الكفالات") + "\n" + T("Under warranty: ", "ضمن الكفالة: ") + deviceRows.Count(d => d.WarrantyEndDate.HasValue && d.WarrantyEndDate.Value.Date >= today) + "\n" + T("Expired: ", "منتهية: ") + expired.Count + "\n" + T("Unknown: ", "غير معروفة: ") + deviceRows.Count(d => d.WarrantyEndDate == null) + "\n" + T("Devices and warranty expiry:", "الأجهزة وتاريخ انتهاء الكفالة:") + "\n" + List(deviceRows.Select(d => d.Name + " — " + Date(d.WarrantyEndDate)));
        }
        if (Has("estimate", "عرض سعر", "عروض الأسعار", "الموافقة")) {
            var pending = await requests.Where(r => r.RequestStatus == "WaitingApproval" && r.Estimates.Any(e => e.Status == "Pending")).Select(r => new {r.ServiceRequestId, r.Device.Name}).ToListAsync();
            return T("Pending estimates", "عروض الأسعار المعلقة") + "\n" + List(pending.Select(r => $"HM-{r.ServiceRequestId} — {r.Name}"));
        }
        if (Has("invoice", "فاتورة", "فواتير")) {
            var invoices = await requests.Where(r => r.Invoice != null && (r.Payment == null || r.Payment.PaymentStatus != "Paid")).Select(r => new {r.ServiceRequestId, r.Device.Name, r.Invoice!.TotalAmount}).ToListAsync();
            return T("Unpaid invoices", "الفواتير غير المدفوعة") + "\n" + T("Total: ", "المجموع: ") + Money(invoices.Sum(r => r.TotalAmount)) + "\n" + List(invoices.Select(r => $"HM-{r.ServiceRequestId} — {r.Name} — {Money(r.TotalAmount)}"));
        }
        if (q != "maintenance due this month" && Has("monthly", "cost", "spend", "spent", "تقرير", "تكاليف", "مدفوعات")) {
            var total = await paid.Where(r => r.Payment!.PaidAt >= month && r.Payment.PaidAt < nextMonth).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0;
            return T("Monthly maintenance summary", "ملخص الصيانة الشهري") + "\n" + T("Confirmed payments: ", "المدفوعات المؤكدة: ") + Money(total) + "\n" + T("Requests created: ", "الطلبات المنشأة: ") + await requests.CountAsync(r => r.CreatedAt >= month && r.CreatedAt < nextMonth) + "\n" + T("Completed this month: ", "المكتملة هذا الشهر: ") + await requests.CountAsync(r => r.RequestStatus == "Completed" && r.CompletedAt >= month && r.CompletedAt < nextMonth);
        }
        if (Has("maintenance", "صيانة")) {
            var currentMonthOnly = q == "maintenance due this month";
            var deviceRows = await devices.OrderBy(d => d.Name).Select(d => new {
                d.Name, d.MaintenanceInterval, d.LastServiceDate, d.PurchaseDate,
                LastCompleted = d.ServiceRequests.Where(r => r.RequestStatus == "Completed" && r.ServiceType == "Maintenance").Max(r => (DateTime?)(r.CompletedAt ?? r.CreatedAt))
            }).ToListAsync();
            var due = deviceRows.Select(d => new {
                d.Name, Months = d.MaintenanceInterval switch { "Every month" => 1, "Every 3 months" => 3, "Every 6 months" => 6, "Every year" => 12, "No schedule" => 0, _ => DeviceInsights.MaintenanceMonths },
                Last = new[] { d.LastServiceDate, d.LastCompleted }.Max() ?? d.PurchaseDate
            }).Where(d => d.Months > 0 && d.Last.HasValue)
                .Select(d => new { d.Name, Due = d.Last!.Value.Date.AddMonths(d.Months) })
                .Where(d => currentMonthOnly ? d.Due >= monthStart && d.Due < monthStart.AddMonths(1) : d.Due <= today).OrderBy(d => d.Due).ToList();
            return (currentMonthOnly ? T("Scheduled maintenance due this month", "الصيانة المجدولة المستحقة هذا الشهر") : T("Scheduled maintenance due (recorded last service or purchase)", "الصيانة المجدولة المستحقة حسب آخر صيانة مسجلة أو الشراء")) + "\n" +
                T("Total: ", "الإجمالي: ") + due.Count + "\n" + List(due.Select(d => d.Name + " — " + Date(d.Due)));
        }
        if (Has("request", "repair", "طلبات", "إصلاح")) {
            var active = await requests.Where(r => r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected").Select(r => new {r.ServiceRequestId, r.Device.Name}).ToListAsync();
            return T("Active service requests", "طلبات الخدمة النشطة") + "\n" + T("Total: ", "المجموع: ") + active.Count + "\n" + List(active.Select(r => $"HM-{r.ServiceRequestId} — {r.Name}"));
        }
        if (Has("location", "branch", "موقع", "فرع"))
        {
            var branches = db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == id);
            var count = await branches.CountAsync();
            var locations = await branches.OrderBy(l => l.Name).ThenBy(l => l.CompanyLocationId)
                .Select(l => new { l.Name, Count = devices.Count(d => d.CompanyLocationId == l.CompanyLocationId) }).Take(31).ToListAsync();
            var unassigned = await devices.CountAsync(d => d.CompanyLocationId == null);
            return T("Equipment by branch", "الأجهزة حسب الفرع") + "\n" + T("Branches: ", "عدد الفروع: ") + count + "\n" +
                List(locations.Select(l => l.Name + ": " + l.Count)) + "\n" + T("Unassigned devices: ", "أجهزة غير مرتبطة بفرع: ") + unassigned;
        }
        var rows = await devices.OrderBy(d => d.Name).ToListAsync();
        if (Has("equipment", "devices", "أجهزة", "اجهزة")) return T("Equipment overview", "ملخص الأجهزة") + "\n" + T("Total: ", "المجموع: ") + rows.Count + "\n" + T("Purchase value: ", "قيمة الشراء: ") + Money(rows.Sum(d => d.PurchasePrice ?? 0)) + "\n" + List(rows.Select(d => d.Name));
        var match = rows.Where(d => !string.IsNullOrWhiteSpace(d.Name) && q.Contains(d.Name.ToLowerInvariant())).ToList();
        if (match.Count > 0) return T("Device information", "معلومات الجهاز") + "\n" + List(match.Select(d => d.Name + " — " + d.ModelNumber + " — " + T("Warranty ends: ", "انتهاء الكفالة: ") + Date(d.WarrantyEndDate)));
        return null;
    }

    public async Task<(string Answer, int? BranchId)> BranchCostsAsync(string userId, int? branchId, bool topDevice)
    {
        var branches = db.CompanyLocations.AsNoTracking().Where(b => b.Company.UserId == userId);
        if (branchId.HasValue) branches = branches.Where(b => b.CompanyLocationId == branchId.Value);
        var today = JordanTime.Today;
        var start = new DateTime(today.Year, today.Month, 1);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var from = TimeZoneInfo.ConvertTimeToUtc(start, zone);
        var to = TimeZoneInfo.ConvertTimeToUtc(start.AddMonths(1), zone);
        var paid = db.ServiceRequests.AsNoTracking().Where(r => r.Device.Company != null && r.Device.Company.UserId == userId && r.Payment != null && r.Payment.PaymentStatus == "Paid" && r.Payment.PaidAt >= from && r.Payment.PaidAt < to);
        var ranked = await branches.Select(b => new { b.CompanyLocationId, b.Name, Total = paid.Where(r => r.Device.CompanyLocationId == b.CompanyLocationId).Sum(r => (decimal?)r.Payment!.Amount) ?? 0 }).OrderByDescending(b => b.Total).ThenBy(b => b.CompanyLocationId).Take(2).ToListAsync();
        if (ranked.Count == 0 || ranked[0].Total <= 0) return (Local("No matching branch with confirmed payments this month.", "لا يوجد فرع مطابق لديه مدفوعات مؤكدة هذا الشهر."), null);
        if (!branchId.HasValue && ranked.Count > 1 && ranked[0].Total == ranked[1].Total) return (Local("Multiple branches share the highest cost this month. Specify a branch ID.", "عدة فروع تتساوى في أعلى تكلفة هذا الشهر. حدد رقم الفرع."), null);
        var branch = ranked[0];
        var answer = Local("Confirmed payments this month (current branch assignment)", "المدفوعات المؤكدة هذا الشهر (حسب ارتباط الجهاز الحالي بالفرع)") + $"\n{branch.Name} — {branch.Total:0.00} JOD";
        if (topDevice)
        {
            var assets = await paid.Where(r => r.Device.CompanyLocationId == branch.CompanyLocationId).GroupBy(r => new { r.DeviceId, r.Device.Name }).Select(g => new { g.Key.DeviceId, g.Key.Name, Total = g.Sum(r => r.Payment!.Amount) }).OrderByDescending(x => x.Total).ThenBy(x => x.DeviceId).Take(2).ToListAsync();
            if (assets.Count > 0) answer += "\n" + Local("Highest device cost: ", "أعلى تكلفة جهاز: ") + string.Join("; ", assets.Where(a => a.Total == assets[0].Total).Select(a => $"{a.Name} — {a.Total:0.00} JOD"));
        }
        return (answer, branch.CompanyLocationId);
    }

    public async Task<string> NotificationsAsync(string userId)
    {
        var notifications = db.Notifications.AsNoTracking().Where(n => n.UserId == userId && !n.IsRead);
        var unread = await notifications.CountAsync();
        var latest = await notifications.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId).Select(n => new { n.Title, n.CreatedAt }).Take(5).ToListAsync();
        return Local($"Notifications\nUnread: {unread}", $"الإشعارات\nغير مقروءة: {unread}") + (latest.Count == 0 ? "" : "\n" + Local("Latest unread notifications:", "آخر الإشعارات غير المقروءة:") + "\n" + string.Join("\n", latest.Select(n => n.CreatedAt.ToString("yyyy-MM-dd") + " — " + n.Title.Replace("\r", " ").Replace("\n", " "))));
    }

    private static string StatusText(string value) => Local(value, value switch {
        "Pending" => "قيد الانتظار", "Assigned" => "تم التعيين", "WaitingApproval" => "بانتظار الموافقة",
        "InProgress" => "قيد التنفيذ", "Completed" => "مكتمل", "Rejected" => "مرفوض", "Cancelled" => "ملغى",
        "RepairStarted" => "بدأ الإصلاح", "OnTheWay" => "في الطريق", "Paid" => "مدفوع", _ => value });

    // Explicit request references are resolved by the server, never by the model.
    public async Task<(string Answer, int? RequestId)> RequestStatusAsync(int requestId, string RoleName, string UserId)
    {
        var requests = db.ServiceRequests.AsNoTracking().Where(r => r.ServiceRequestId == requestId);
        requests = RoleName switch {
            "Individual" => requests.Where(r => r.UserId == UserId && r.Device.UserId == UserId && r.Device.CompanyId == null),
            "Company" => requests.Where(r => r.Device.Company != null && r.Device.Company.UserId == UserId),
            "Technician" => requests.Where(r => r.Technician != null && r.Technician.UserId == UserId),
            "ServiceCenter" => requests.Where(r => r.ServiceCenter != null && r.ServiceCenter.UserId == UserId),
            "Admin" => requests,
            _ => requests.Where(r => false)
        };
        var row = await requests.Select(r => new { r.ServiceRequestId, r.RequestStatus, r.CreatedAt, Payment = r.Payment == null ? null : r.Payment.PaymentStatus }).SingleOrDefaultAsync();
        if (row == null) return (Local("No accessible request matches that number.", "لا يوجد طلب متاح بهذا الرقم."), null);
        string Status(string value) => Local(value, value switch {
            "Pending" => "قيد الانتظار", "Assigned" => "تم التعيين", "WaitingApproval" => "بانتظار الموافقة",
            "InProgress" => "قيد التنفيذ", "Completed" => "مكتمل", "Rejected" => "مرفوض", "Cancelled" => "ملغى",
            "RepairStarted" => "بدأ الإصلاح", "OnTheWay" => "في الطريق", "Paid" => "مدفوع", _ => value });
        return (Local("Request status", "حالة الطلب") + $"\nHM-{row.ServiceRequestId}\n" + Local("Status: ", "الحالة: ") + Status(row.RequestStatus) + "\n" + Local("Payment: ", "الدفع: ") + (row.Payment == null ? Local("No payment record", "لا يوجد سجل دفع") : Status(row.Payment)), row.ServiceRequestId);
    }

    public async Task<string> PublicPricingAsync(string? kind = null)
    {
        var providers = kind == "AI" ? new List<ProviderPlan>() : await db.ProviderPlans.AsNoTracking()
            .Where(p => p.IsActive && (kind == null || p.ProviderType == kind))
            .OrderBy(p => p.ProviderType).ThenBy(p => p.MonthlyPrice).ToListAsync();
        var ai = kind == null || kind == "AI" ? await db.AIPlans.AsNoTracking().OrderBy(p => p.MonthlyPrice).ToListAsync() : new List<AIPlan>();
        string ProviderName(ProviderPlan p) => p.ProviderType switch
        {
            "Technician" => Local("Technician", "الفني"),
            "ServiceCenter" => Local("Authorized service center", "الوكيل / مركز الصيانة"),
            "Company" => Local("Company", "الشركة"),
            _ => p.Name
        };
        string Money(decimal amount, string currency) => amount.ToString("0.##") + " " + (currency == "JOD" ? Local("JOD", "د.أ") : currency);
        string Trial(int days) => days > 0 ? Local($"; {days} trial days", $"؛ تجربة {days} يوم") : "";
        var lines = providers.Select(p => "• " + ProviderName(p) + ": " + Money(p.MonthlyPrice, p.Currency) + Local(" / month", " / شهر") + Trial(p.TrialDays))
            .Concat(ai.Select(p => "• " + (p.IsPremium ? Local("AI Premium", "الذكاء الاصطناعي المميز") : Local("AI Free", "الذكاء الاصطناعي المجاني")) + ": " +
                Money(p.MonthlyPrice, "JOD") + Local(" / month", " / شهر") +
                Local($"; {p.DailyMessageLimit} messages/day", $"؛ {p.DailyMessageLimit} رسالة يومياً") + Trial(p.TrialDays))).ToList();
        return lines.Count == 0 ? Local("No plans are currently listed.", "لا توجد باقات مدرجة حالياً.") :
            Local("Current subscription prices", "أسعار الاشتراكات الحالية") + "\n" + string.Join("\n", lines) +
            (kind == null ? "\n\n" + Local("AI plans are separate from company and provider subscriptions. Repair service charges are separate.", "اشتراكات الذكاء الاصطناعي منفصلة عن اشتراكات الشركات ومقدمي الخدمة. أجور الإصلاح منفصلة.") : "");
    }

}
