# Prompt For Implementing Email Verification In HOMEmind

انسخي النص التالي وأرسليه للمبرمجة:

```text
أريد إضافة Email Verification كاملة إلى تطبيق HOMEmind ASP.NET Core MVC الموجود، بدون إعادة تصميم الواجهة وبدون كسر التسجيل الحالي أو الـ roles أو الـ workflows.

أولاً افحص المشروع قبل التعديل، خصوصاً:
- Controllers/AccountController.cs
- Program.cs
- Models/ApplicationUser.cs
- ViewModels/RegisterViewModel.cs
- Views/Home/Login.cshtml
- Views/Account/Register.cshtml
- ملف HomeMindOrange1.csproj

المطلوب:

1. إنشاء خدمة إرسال بريد مستقلة مثل EmailSender/IEmailSender.
   - استخدم SMTP أو مزوداً مثل SendGrid حسب الموجود في المشروع.
   - لا تضع كلمة المرور أو API key داخل الكود أو appsettings committed.
   - اقرأ الإعدادات من User Secrets أو environment variables.
   - لا تسجل كلمات المرور أو tokens في logs.

2. تسجيل الخدمة في Program.cs.
   - لا تستخدم Fake email sender في Production.
   - إذا كان الوضع Development بدون إعداد بريد، اجعل التطبيق يعطي رسالة واضحة أو استخدم Development logger اختياري فقط.

3. تفعيل Identity email confirmation:
   - غيّر RequireConfirmedAccount إلى true.
   - لا تسمح بتسجيل الدخول قبل تأكيد البريد.
   - تأكد أن EmailConfirmed = false عند إنشاء المستخدم الجديد.
   - لا تغيّر EmailConfirmed للحسابات القديمة تلقائياً إلا بقرار واضح.

4. تعديل Register في AccountController:
   - بعد CreateAsync وإضافة الـ role والبيانات المرتبطة، أنشئ email confirmation token باستخدام UserManager.GenerateEmailConfirmationTokenAsync.
   - شفّر token داخل query string باستخدام WebEncoders.Base64UrlEncode.
   - ابنِ رابطاً مطلقاً باستخدام Url.Action مع scheme الصحيح.
   - أرسل رسالة البريد للمستخدم.
   - لا تعمل SignInAsync بعد التسجيل مباشرة.
   - اعرض صفحة أو رسالة: تم إنشاء الحساب، يرجى فحص البريد.
   - حافظ على transaction وCompany/Technician/ServiceCenter creation.
   - إذا فشل إرسال البريد، لا تجعل الحساب غير مؤكد وقم بإظهار حالة واضحة مع إمكانية إعادة الإرسال.

5. إضافة endpoint عام ConfirmEmail:
   - [AllowAnonymous]
   - يستقبل userId وcode.
   - يتحقق من userId وcode الفارغين.
   - يستدعي ConfirmEmailAsync.
   - إذا نجح، يعرض صفحة نجاح ويتيح Login.
   - إذا فشل، يعرض صفحة خطأ بدون كشف معلومات حساسة.
   - اجعل الرابط one-time عملياً: بعد التأكيد لا يعيد تفعيل شيء ولا يسبب خطأ مربكاً.

6. إضافة Resend Confirmation Email:
   - صفحة/POST للمستخدم غير المؤكد.
   - لا تكشف هل البريد موجود أم لا عند المستخدم غير المسجل.
   - طبّق rate limiting أو cooldown لمنع spam.
   - استخدم token جديداً.
   - لا تسمح بإرسال البريد لحساب مؤكد.

7. تعديل Login:
   - بعد صحة البريد وكلمة المرور، إذا EmailConfirmed == false لا تنشئ session.
   - اعرض رسالة عامة: يجب تأكيد البريد أولاً.
   - وفّر رابط إعادة الإرسال.
   - لا تكشف معلومات غير ضرورية عن الحساب.

8. الواجهة:
   - أضف صفحة ConfirmEmail/EmailConfirmationResult.
   - أضف رسائل نجاح وفشل واضحة بالعربي والإنجليزي إن كان localization موجوداً.
   - لا تعيد تصميم الصفحة؛ أضف العناصر الضرورية فقط.

9. الإعدادات المطلوبة:
   - EmailSettings: Host, Port, Username, Password, FromEmail, FromName, EnableSsl.
   - ضع القيم السرية في User Secrets أو environment variables.
   - أضف مثالاً غير سري في appsettings.Development.example.json فقط، وليس أسراراً حقيقية.
   - وثّق أوامر dotnet user-secrets set بدون كتابة أي secret حقيقي داخل repository.

10. الاختبارات المطلوبة:
   - Registration creates EmailConfirmed=false.
   - Registration does not sign the user in.
   - Confirmation link is generated with encoded token.
   - Valid link confirms the correct user.
   - Invalid token is rejected.
   - Token for user A cannot confirm user B.
   - Login before confirmation is rejected.
   - Login after confirmation succeeds.
   - Resend works and is rate limited.
   - Duplicate email remains rejected.
   - Technician, ServiceCenter, CompanyAdmin, and Individual registration all require confirmation.
   - Company/Technician/ServiceCenter records are not duplicated when email sending succeeds.
   - Email sending failure is handled without leaking secrets or returning a server exception.
   - Add automated tests if a test project exists; otherwise create a minimal integration test plan and do not invent PASS results.

11. بعد التنفيذ:
   - اعرض كل الملفات التي تغيرت.
   - اشرح data flow: Register -> UserManager -> token -> email -> ConfirmEmail -> EmailConfirmed -> Login.
   - شغّل build/tests.
   - لا تدّعِ أن البريد يعمل فعلياً إلا بعد اختبار SMTP أو مزود البريد باستخدام حساب اختبار.
   - لا تستخدم بريد أو بيانات عملاء حقيقية.
```

## Current HOMEmind finding

المشروع الحالي يحتوي على تسجيل المستخدمين والأدوار، لكنه لا يحتوي فعلياً على Email Confirmation. في `Program.cs` قيمة `RequireConfirmedAccount` حالياً false، وفي `AccountController.Register` يتم تنفيذ `SignInAsync` مباشرة بعد إنشاء الحساب. لذلك يجب تنفيذ التعديلات أعلاه قبل اعتبار التحقق من البريد فعالاً.
