namespace HomeMindOrange1.Services;

// Exact shortcuts avoid model inference. Free-form requests still use the constrained planner.
public sealed record ChatbotOperation(string Code, string Query, string Arabic, string Description);

public static class ChatbotOperations
{
    public static ChatbotOperation[] ForRole(string role)
    {
        ChatbotOperation[] items = role switch
        {
            "Individual" => [
                new("devices", "My devices", "أجهزتي", "list owned devices and warranties"),
                new("requests", "My requests", "طلباتي", "latest owned service requests"),
                new("invoices", "Unpaid invoices", "الفواتير غير المدفوعة", "unpaid invoices"),
                new("ai_quota", "Subscription", "اشتراك الذكاء الاصطناعي", "AI plan, daily limit and remaining messages"),
                new("paid_total", "Total confirmed service payments", "إجمالي مدفوعات الصيانة", "all-time confirmed maintenance payments, never invoice totals"),
                new("paid_month", "Confirmed service payments this month", "مدفوعات الصيانة هذا الشهر", "confirmed maintenance payments this calendar month")],
            "Company" => [
                new("equipment", "Equipment overview", "ملخص الأجهزة", "equipment count and purchase value across company"),
                new("warranties", "Warranty overview", "ملخص الكفالات", "company-wide warranty overview"),
                new("maintenance_due", "Maintenance due", "الصيانة المستحقة", "company-wide scheduled maintenance due"),
                new("requests", "Active requests", "طلبات الخدمة النشطة", "active company requests"),
                new("estimates", "Pending estimates", "عروض الأسعار المعلقة", "pending company estimates"),
                new("invoices", "Unpaid invoices", "الفواتير غير المدفوعة", "company unpaid invoices"),
                new("monthly", "Monthly report", "تقرير شهري", "this month's company-wide paid maintenance and requests"),
                new("branches", "Locations", "الفروع", "company branches and equipment counts"),
                new("subscription", "Subscription", "اشتراك الشركة", "company platform subscription, not AI"),
                new("ai_quota", "AI quota", "اشتراك الذكاء الاصطناعي", "separate AI plan, remaining messages and daily allowance"),
                new("subscription_compare", "Compare company and AI subscriptions", "الفرق بين اشتراك الشركة واشتراك الذكاء الاصطناعي", "compare company and AI subscription features, current catalog prices, and account status"),
                new("paid_total", "Total confirmed service payments", "إجمالي مدفوعات الصيانة", "all-time confirmed maintenance payments"),
                new("paid_month", "Confirmed service payments this month", "مدفوعات الصيانة هذا الشهر", "confirmed maintenance payments this month"),
                new("branch_costs", "Branch costs this month", "تكاليف الفروع هذا الشهر", "recorded confirmed maintenance payments grouped by current branch this month"),
                new("maintenance_month", "Maintenance due this month", "الصيانة المستحقة هذا الشهر", "scheduled maintenance dates in current Jordan calendar month"),
                new("highest_branch", "", "", "branch with highest confirmed payments this month"),
                new("highest_branch_device", "", "", "highest-cost device in highest-cost branch this month"),
                new("previous_branch_device", "", "", "highest-cost device this month in previously referenced branch")],
            "Admin" => [
                new("users", "Platform users", "مستخدمو المنصة", "registered account count"),
                new("verification", "Pending verifications", "طلبات التحقق", "pending company and service-center verification counts"),
                new("requests", "Platform requests", "طلبات المنصة", "request counts by status"),
                new("subscriptions", "Subscriptions", "الاشتراكات", "platform subscriptions and separate AI subscriptions"),
                new("ai_subscriptions", "AI subscriptions", "اشتراكات الذكاء الاصطناعي", "AI paid subscriptions and trial counts; current month's completed AI orders"),
                new("contact", "Contact messages", "رسائل التواصل", "unread and total contact-message counts, not contents"),
                new("audit", "Audit log", "سجل التدقيق", "today's audit event counts, not personal details"),
                new("monthly", "Monthly report", "تقرير شهري", "this month's request counts by status")],
            "ServiceCenter" => [
                new("requests", "Warranty requests", "طلبات الكفالة", "center warranty requests by status"),
                new("staff", "My technicians", "فنيو المركز", "center technicians total and available"),
                new("reviews", "My reviews", "تقييماتي", "center rating summary"),
                new("monthly", "Monthly report", "تقرير شهري", "this month's center request counts"),
                new("subscription", "Subscription", "الاشتراك", "center subscription")],
            "Technician" => [
                new("requests", "My requests", "طلبات الخدمة", "assigned request counts"),
                new("earnings", "My earnings", "أرباحي", "recorded confirmed service payments across all dates"),
                new("reviews", "My reviews", "تقييماتي", "review average and count"),
                new("appointments", "Today's appointments", "مواعيد اليوم", "today's scheduled appointments"),
                new("pending", "Pending requests", "الطلبات الجديدة", "pending assigned requests"),
                new("approval", "Waiting for approval", "بانتظار الموافقة", "assigned requests awaiting approval"),
                new("monthly", "Monthly report", "تقرير شهري", "this month's assigned requests and recorded payments"),
                new("subscription", "Subscription", "الاشتراك", "technician provider subscription")],
            _ => []
        };
        if (role == "Visitor") return items;
        return [.. items, new("notifications", "Notifications", "الإشعارات", "unread notifications"),
            new("request_followup", "", "", "follow-up about previously referenced request or payment")];
    }
    // Match clear account questions before asking a model. Only return operations allowed for this role.
    // Unknown periods or named-device financial queries are not silently treated as all-account totals.
    public static string? AccountIntent(string question, string role)
    {
        if (role is not ("Individual" or "Company")) return null;
        var q = question.ToLowerInvariant().Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ى', 'ي').Replace('ة', 'ه');
        q = System.Text.RegularExpressions.Regex.Replace(q, @"[\u064B-\u065F\u0670\u0640]", "");
        q = " " + System.Text.RegularExpressions.Regex.Replace(q, @"[^\p{L}\p{Nd}]+", " ").Trim() + " ";
        bool Has(params string[] terms) => terms.Any(term => q.Contains(term, StringComparison.Ordinal));
        var ai = Has(" ai ", "artificial intelligence", "ذكاء اصطناعي", "الذكاء الاصطناعي", "quota", "message allowance") || Has("رساله", "رسائل", "messages", "message") && Has("كم", "ضايل", "ضال", "متبقي", "باقي", "remaining", "how many", "limit", "حد", "رصيد");
        var subscription = Has("subscription", "اشتراك", "باقه", "الباقات", " ai plan", "my plan", "current plan", "خطه الاشتراك");
        var branch = Has("branch", "branches", "locations", "فرع", "فروع", "مواقع الشركه");
        var company = Has("company", "شركه", "شركات");
        var compare = Has("difference", "compare", "فرق", "مقارنه");
        if (role == "Company" && subscription && (compare || (company && ai && Has(" and ", " واشتراك", " مقابل ")))) return "subscription_compare";
        if (ai && !Has("contact", "support", "تواصل", "دعم", "notification", "اشعار") && (subscription || Has("quota", "رساله", "رسائل", "message", "رصيد", "remaining", "متبقي", "ضايل", "ضال", "باقي"))) return "ai_quota";
        if (subscription && !Has("how to", "كيف اشترك", "كيف ارفع", "كيف اجدد", "كيف الغي", "cancel", "renew")) return role == "Company" ? "subscription" : "ai_quota";

        var thisMonth = Has("this month", "current month", "هذا الشهر", "هالشهر", "الشهر الحالي");
        var unsupportedPeriod = Has("last month", "previous month", "last year", "this year", "today", "yesterday", "last week", "this week",
            "الشهر الماضي", "الشهر اللي فات", "الشهر السابق", "السنه", "العام", "اليوم", "امس", "الاسبوع", "البارح", "من تاريخ", "between", " since ");
        var paid = Has("paid", "spend", "spent", "payment", "دفعت", "دفعنا", "دفعته", "مدفوع", "صرفت") || Has("تكاليف", "تكلفه", "مصاريف", "مصروف", "cost") && Has("maintenance", "repair", "صيانه", "تصليح", "branch", "فرع", "فروع");
        var unpaid = Has("unpaid", "not paid", "غير مدفوع", "مش مدفوع", "مستحقات");
        var namedDevice = Has("washing machine", "washer", "refrigerator", "fridge", "television", "heater", "dryer", "غسال", "ثلاج", "سخان", "تلفزيون", "شاشه", "نشاف", "جهاز رقم");
        if (paid && !unpaid && !Has("how to", "كيف ادفع", "كيف الدفع", "payment method", "طريقه الدفع", "paypal", "estimate", "quote", "عرض سعر", "عرض السعر", "كم رح", "will cost"))
        {
            if (unsupportedPeriod || (role == "Individual" && namedDevice)) return "other";
            if (role == "Company" && branch)
            {
                if (Has("that branch", "this branch", "هالفرع", "هذا الفرع", "الفرع نفسه") && Has("device", "equipment", "جهاز")) return "previous_branch_device";
                if (Has("highest", "most expensive", "most costly", "top ", "اكثر", "اعلى", "اغلى"))
                    return Has("device", "equipment", "جهاز") ? "highest_branch_device" : "highest_branch";
                return "branch_costs";
            }
            // Avoid answering a specific proposed quote as an already paid amount.
            if (!Has("estimate", "quote", "عرض سعر", "عرض السعر", "كم رح", "will cost"))
                return thisMonth ? "paid_month" : "paid_total";
        }
        if (role == "Company")
        {
            if (branch && Has("كم", "عدد", "how many", "number of", "list", "all", "كل", "ما هي", "شو", "what", "عندي", "our")) return "branches";
            if (Has("warranty", "كفال", "ضمان")) return "warranties";
            if (Has("estimate", "quote", "عرض سعر", "عروض الاسعار", "عروض سعر", "بانتظار الموافقه")) return "estimates";
            if (unpaid || Has("invoice", "فاتور", "فواتير")) return "invoices";
            if (Has("maintenance", "صيانه", "صيانات") && Has("due", "scheduled", "مستحق", "مجدول", "موعد", "متاخر"))
                return unsupportedPeriod ? "other" : thisMonth ? "maintenance_month" : "maintenance_due";
            if (Has("request", "طلبات", "طلباتي")) return "requests";
            if (Has("monthly report", "تقرير شهري", "تقرير الشهر")) return "monthly";
            if (Has("devices", "equipment", "اجهز", "جهاز")) return "equipment";
        }
        if (Has("notification", "اشعار", "اشعارات", "تنبيه", "تنبيهات")) return "notifications";
        return null;
    }

    public static string? Exact(string question, ChatbotOperation[] operations)
    {
        var q = question.Trim().TrimEnd('?', '؟', '.', '!').Trim().Replace('’', '\'');
        foreach (var operation in operations)
            if (!string.IsNullOrEmpty(operation.Query) &&
                (q.Equals(operation.Query, StringComparison.OrdinalIgnoreCase) || q.Equals(operation.Arabic, StringComparison.OrdinalIgnoreCase)))
                return operation.Code;
        return q.ToLowerInvariant() switch
        {
            "hello" or "hi" or "hey" or "مرحبا" or "مرحباً" or "السلام عليكم" => "guide_greeting",
            "pricing" or "plans" or "prices" or "الأسعار" or "الباقات" => "guide_pricing",
            "contact us" or "اتصل بنا" => "guide_support",
            _ => null
        };
    }
}
