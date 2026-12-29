using System.Text.RegularExpressions;
namespace HomeMindOrange1.Services;

public static class CustomerAiWorkflow
{
    public const string Policy = "\nFinal rules: never instruct the customer to remove covers, clean internal heating elements, use pressure washers, or handle electrical/gas components. Internal work is for qualified technicians only. Never advise higher water temperature because children or elderly people are present. Missing records do not prove maintenance was never done. If professional inspection is needed now, end with [TECHNICIAN] and do not ask for permission again. For explicit service consent end with [REQUEST]. If a short yes follows an ambiguous diagnostic question, clarify; if it follows a service offer, acknowledge and show the service option. Do not mention unrelated historical symptoms. Use natural Arabic: أقدام الغسالة، حوض الغسالة، الترسبات. For severe vibration or grinding advise stopping use until inspection. Never claim a component failure is confirmed by symptoms alone. For preventive advice give external safe actions only. No internal repair steps. For wet laundry first distinguish standing water from incomplete spin; absence of an error code does not rule out faults. Do not ask customers to test internal sensors. Before any user-accessible drain filter check, require safe power isolation, cooled water and manual instructions; never open it during leakage or flooding. Do not assume program times or temperatures without verified specifications. Missing records and age alone do not establish prior faults or urgency. Route service through HOMEmind, not external providers. Keep the response concise.";
    private static bool Match(string text, string pattern) => Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    public static bool HasServiceConsent(string question, IEnumerable<OllamaService.ChatMessage> history, string stage)
    {
        var q = question.Trim();
        var previous = history.LastOrDefault(m => m.Role == "assistant")?.Content ?? "";
        var yes = Match(q, @"^(?:نعم|أجل|اجل|آه|اه|أه|ايوه|أيوه|أكيد|اكيد|تمام|yes|sure|ok)(?:\s+(?:أرغب|ارغب|بدي|please))?[.!؟\s]*$");
        var priorOffer = Match(previous, @"(?:هل\s+(?:ترغب|تريد|تود).{0,100}(?:خدمة|فني)|would you like.{0,100}(?:technician|service)|do you want.{0,100}(?:technician|service))");
        var direct = Match(q, @"^(?:نعم[،, ]*|اه[،, ]*)?(?:بدي|أريد|اريد|اطلب|أطلب|احجز|أحجز|أفضل|افضل)\s+(?:(?:أن|ان|أطلب|اطلب|طلب|لي|أجيب|اجيب|حجز)\s+)*(?:فني|خدمة|مركز صيانة)|^(?:please\s+)?(?:i\s+(?:want|need)\s+(?:to\s+)?(?:book|request|call)?\s*(?:a\s+)?|book\s+|request\s+)(?:technician|service|repairman)");
        var decline = Match(q, @"^(?:لا|مش|ما بدي|لا أريد|لا اريد|no|not now)(?:\s|[.!،؟]|$)");
        return !decline && (direct || (yes && (priorOffer || stage == "Escalation")));
    }
    public static (string Answer, bool Offer) Evaluate(string question, IEnumerable<OllamaService.ChatMessage> history, string answer, string stage, bool diagnosis, bool arabic)
    {
        var q = question.Trim();
        var decline = Match(q, @"^(?:لا|مش|ما بدي|لا أريد|لا اريد|no|not now)(?:\s|[.!،؟]|$)");
        var danger = answer.Contains("[DANGER]");
        var unsafeAdvice = Match(answer, @"(?:يُنصح|ينصح|قم|يمكنك|عليك|يجب).{0,45}(?:إزالة الغطاء|ازالة الغطاء|فك الغطاء|فتح الغطاء|تنظيف عنصر التسخين)|غسالة ضغط|pressure washer|تنظيف عنصر التسخين|تنظيف التسخين|إزالة الغطاء|ازالة الغطاء|(?:remove|open|unscrew)\s+(?:the\s+)?(?:cover|casing|panel)|(?:إلا إذا|الا اذا).{0,45}(?:أطفال|اطفال|كبار)");
        // Conservative fallback: never display a detected unsafe instruction.
        if (unsafeAdvice)
        {
            answer = arabic ? "لا تفك الغطاء أو تتعامل مع المكونات الداخلية. اقتصر على الملاحظات الخارجية الآمنة واتبع دليل الجهاز. يلزم فني مؤهل لفحص المكونات الداخلية." : "Do not open the appliance or handle internal components. Limit checks to safe external observations and follow the manual. A qualified technician should inspect internal components.";
            if (danger) answer += arabic ? " توقف عن الاستخدام وابتعد عن الخطر واعزل الكهرباء فقط من مكان جاف وآمن. عند خطر فوري اتصل بالطوارئ من مكان آمن. [DANGER]" : " Stop using the appliance and isolate power only from a dry, safe location. For immediate danger contact emergency services from safety. [DANGER]";
        }
        var professional = (diagnosis && Match(answer, @"(?:يتطلب|يحتاج|يلزم|ضروري).{0,65}(?:فحص.{0,20}(?:فني|متخصص)|فني|مختص)|(?:requires|needs).{0,40}(?:technician|professional inspection)")) || answer.Contains("[TECHNICIAN]") || (diagnosis && answer.Contains("[FAILED]"));
        var consent = HasServiceConsent(question, history, stage);
        var offer = danger || unsafeAdvice || (!decline && (consent || (!answer.Contains("[OFFTOPIC]") && !answer.Contains("[GENERAL]") && (professional || answer.Contains("[REQUEST]")))));
        if (consent && !danger && !unsafeAdvice)
            answer = arabic ? "يمكنك متابعة طلب الخدمة باستخدام الزر أدناه ومراجعة وصف المشكلة قبل إرسال الطلب." : "Use the button below to continue and review the problem description before submitting your request.";
        return (answer, offer);
    }
}
