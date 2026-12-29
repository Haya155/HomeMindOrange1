using HomeMindOrange1.Services;
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using HomeMindOrange1.Controllers;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using System.Net;

var count = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); count++; }

Check(!InvoiceCheckoutService.ValidSignature(" ") && InvoiceCheckoutService.ValidSignature("Customer Test"), "Signature input must be nonempty.");
var workflow = new ServiceRequest { RequestStatus = "AwaitingPayment", Payment = new Payment { PaymentMethod = "PayPal", PaymentStatus = "Paid" } };
Check(MaintenanceWorkflow.Stage(workflow) == "AwaitingTechnicianSignature", "Paid service remains open until final approval.");
workflow.RequestStatus = "Completed";
Check(MaintenanceWorkflow.Stage(workflow) == "Completed", "Completed is a distinct terminal state.");
Check(!CustomerAiReports.IsStandalone(AIFeature.AdvancedDiagnosis), "Device diagnosis remains a conversation.");
foreach (var feature in new[] { AIFeature.MaintenanceAdvice, AIFeature.MaintenanceHistoryAnalysis, AIFeature.RepairOrReplace, AIFeature.ImageAnalysis })
    Check(CustomerAiReports.IsStandalone(feature), "Analytical features must be standalone.");
Check(CustomerAiReports.ValidQuotes(AIFeature.RepairOrReplace, 0m, 320m), "An explicit zero-cost repair quote is valid.");
Check(!CustomerAiReports.ValidQuotes(AIFeature.RepairOrReplace, -1m, 320m), "Negative repair quotes must be rejected.");
Check(!CustomerAiReports.ValidQuotes(AIFeature.RepairOrReplace, 65m, 0m), "Zero replacement quote must be rejected.");
Check(!CustomerAiReports.ValidQuotes(AIFeature.ImageAnalysis, 65m, null), "Other report types must not accept quotes.");
var standaloneContext = CustomerAiReports.CreateFinancialContext(null, null, null, null, "Unknown", 65m, 320m);
Check(standaloneContext.CurrentRepairQuote == 65m && standaloneContext.CurrentReplacementQuote == 320m && standaloneContext.RepairToReplacementRatio == 20.3125m, "Typed report quotes must be used directly.");
Check(CustomerAiReports.QuoteComparison(null, 320m, false) == null, "An absent repair quote must not yield a comparison.");
var reportQuestion = CustomerAiReports.StandaloneQuestion(AIFeature.RepairOrReplace, true, 65m, null);
Check(reportQuestion.Contains("repair 65 JOD") && !reportQuestion.Contains("replacement 0 JOD") && reportQuestion.Contains("أجب بالعربية"), "A report request must preserve missing quotes and language.");
var context = CustomerAiReports.CreateFinancialContext(null, 75m, 25m, null, "Unknown", new[] { "new 500 JOD" });
Check(context.PurchasePrice == null && context.CurrentRepairQuote == null && context.RepairToReplacementRatio == null && context.DeviceAgeDays == null, "Missing facts must remain null.");
Check(CustomerAiReports.QuoteComparison(new[] { "new 500 JOD" }, false) == null, "A replacement quote alone must not imply free repair.");
var legacy = CustomerAiReports.CreateFinancialContext("Original purchase price: Not recorded\nTotal paid completed services: 75 JOD", null, Array.Empty<string>());
Check(legacy.PurchasePrice == null, "Legacy text parsing must not cross a line.");
var updated = CustomerAiReports.CreateFinancialContext(800m, 75m, 25m, 1000, "Expired", new[] { "100 JOD repair", "repair 150 JOD; replacement 500 JOD" });
Check(updated.CurrentRepairQuote == 150m && updated.CurrentReplacementQuote == 500m && updated.RepairToReplacementRatio == 30m, "Latest quote must win across both word orders.");
Check(CustomerAiReports.ValidateAnalysis("Recorded costs / purchase price 9.375%", updated, Array.Empty<OllamaService.ChatMessage>()), "Historical and current quote ratios must remain distinct.");
var zero = CustomerAiReports.CreateFinancialContext(null, null, null, null, "Unknown", new[] { "repair 0 JOD; new 500 JOD" });
Check(zero.CurrentRepairQuote == 0m && zero.RepairToReplacementRatio == 0m, "Explicit free repair differs from an absent quote.");
var unknown = CustomerAiReports.CreateFinancialContext(null, null, null, null, "Unknown", new[] { "repair unknown; new 500 JOD" });
Check(unknown.CurrentRepairQuote == null, "Unknown repair must not consume replacement amount.");
var arabic = CustomerAiReports.CreateFinancialContext(null, null, null, null, "Unknown", new[] { "الإصلاح ١٥٠ دينار، الجديد ١٬٥٠٠ دينار" });
Check(arabic.CurrentRepairQuote == 150 && arabic.CurrentReplacementQuote == 1500, "Arabic digits and thousands must retain values.");
string Analysis(string reasoning) => JsonSerializer.Serialize(new { recommendation = "repair", reasoning, evidenceReferences = new[] { "CurrentRepairQuote" }, missingInformation = Array.Empty<string>(), conditions = Array.Empty<object>(), uncertainty = "Future reliability is unknown.", followUpQuestion = (string?)null });
try { CustomerAiReports.ParseAndValidateStructured(Analysis("Repair costs 999 JOD."), updated, false); throw new Exception("Unsupported narrative number passed validation."); }
catch (InvalidOperationException) { count++; }
foreach (var unsafeReason in new[] { "Repair costs 999. It needs review.", "[DANGER] repair costs 999 JOD." })
{
    try { CustomerAiReports.ParseAndValidateStructured(Analysis(unsafeReason), updated, false); throw new Exception("Unsupported numeric narrative bypassed validation."); }
    catch (InvalidOperationException) { count++; }
}
Check(CustomerAiReports.ParseAndValidateStructured(Analysis("Repair costs 150 JOD."), updated, false).Contains("150"), "A supported numeric claim should remain usable.");
var present = CustomerAiReports.PresentRepair("Recommendation: Repair\nRepair costs less.\nEvidence: CurrentRepairQuote\nMissing information: Fault details\nConditions: Confirm the estimate\nUncertainty: No physical inspection", false);
Check(present.Recommendation == "repair" && present.Sections.SequenceEqual(new[] { "Repair costs less.", "Fault details", "Confirm the estimate", "No physical inspection" }), "Report must retain the validated recommendation, reasoning and caveats without internal field names.");
var translatedPresent = CustomerAiReports.PresentRepair("التوصية: الاستبدال\nالاستبدال أفضل.\nمصادر الأدلة: DeviceAgeDays\nالمعلومات الناقصة: لا يوجد\nالشروط: فحص الجهاز\nعدم اليقين: النتيجة تقديرية", true);
Check(translatedPresent.Recommendation == "replace" && translatedPresent.Sections[3] == "النتيجة تقديرية", "Arabic reports retain the same stable recommendation codes.");
var noCosts = CustomerAiReports.Build(true, false, "Device", null, null, "Unknown", null, null, JordanTime.Today, 500m, 2, 0, 0m, 0);
Check(noCosts.Contains("Total paid completed services: Unavailable") && noCosts.Contains("Recorded costs / purchase price: Unavailable"), "No recorded paid services must not become zero cost.");
var mismatchPhoto = CustomerAiReports.ParsePhoto("""{"match":"mismatch","detectedDevice":"Television","findings":"","cause":"","action":"","needsService":false,"danger":false}""");
Check(mismatchPhoto.Match == "mismatch" && !mismatchPhoto.NeedsService, "A mismatched appliance is not a valid service report.");
try { CustomerAiReports.ParsePhoto("""{"match":"match","detectedDevice":"Television"}"""); throw new Exception("Incomplete photo report accepted."); }
catch (InvalidOperationException) { count++; }
var errors = new ModelStateDictionary();
DeviceFormRules.Validate(new DeviceFormViewModel { PurchaseDate = JordanTime.Today.AddDays(1), WarrantyEndDate = JordanTime.Today, LastServiceDate = JordanTime.Today.AddDays(1) }, errors);
Check(errors.ContainsKey("PurchaseDate") && errors.ContainsKey("WarrantyEndDate") && errors.ContainsKey("LastServiceDate"), "All date relationships must be validated in the shared rule.");
errors.Clear(); DeviceFormRules.Validate(new DeviceFormViewModel { MaintenanceInterval = "", ReminderLead = "" }, errors);
Check(errors.IsValid, "Optional schedule fields may remain empty.");

// Real controller path with deterministic Identity outcomes; no SQL connection is opened.
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options;
await using var db = new ApplicationDbContext(options);
var confirmed = new ApplicationUser { Id = "test-user", Email = "test@example.invalid", EmailConfirmed = true };
using var manager = new TestUsers(db, confirmed);
foreach (var outcome in new[] { SignInResult.Failed, SignInResult.LockedOut, SignInResult.NotAllowed })
{
    using var signIn = new TestSignIn(manager, outcome);
    var controller = new AccountController(manager, signIn, db, NullLogger<AccountController>.Instance, new TestEmail(), new ConfigurationBuilder().Build());
    var http = new DefaultHttpContext();
    controller.ControllerContext = new ControllerContext { HttpContext = http };
    controller.Url = new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(new ActionContext(http, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()));
    var result = await controller.Login(new LoginViewModel { Email = confirmed.Email, Password = "wrong" }, null, null);
    Check(result is ViewResult && !signIn.IssuedCookie, "Failed or locked out Identity result must never issue an authentication cookie.");
}

// Exercise actual PayPal parsing using a fake transport, never external credentials or money.
var handler = new PayPalFixtureHandler();
var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PayPal:ClientId"] = "test", ["PayPal:Secret"] = "test" }).Build();
var paypal = new PayPalService(new HttpClient(handler), settings);
var details = await paypal.GetOrderAsync("ORDER-1");
Check(details.Status == "COMPLETED" && details.Value == 14.1m && details.Capture?.CaptureId == "CAPTURE-1" && details.Capture.Completed, "A completed remote order must be recoverable without another capture.");
Check(handler.Captures == 0, "Reading an already captured order must not capture again.");
await InvoiceSqlTests.RunAsync();
Console.WriteLine($"PASS: {count} regression assertions. No application data or real payment was used.");

sealed class TestEmail : IEmailService { public Task<bool> SendAsync(string to, string subject, string htmlBody) => Task.FromResult(true); }
sealed class TestUsers : UserManager<ApplicationUser>
{
    private readonly ApplicationUser user;
    public TestUsers(ApplicationDbContext db, ApplicationUser user) : base(new UserStore<ApplicationUser, IdentityRole, ApplicationDbContext>(db), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(), Array.Empty<IUserValidator<ApplicationUser>>(), Array.Empty<IPasswordValidator<ApplicationUser>>(), new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), new EmptyServices(), NullLogger<UserManager<ApplicationUser>>.Instance) => this.user = user;
    public override Task<ApplicationUser?> FindByEmailAsync(string email) => Task.FromResult<ApplicationUser?>(user);
}
sealed class TestSignIn : SignInManager<ApplicationUser>, IDisposable
{
    private readonly SignInResult outcome;
    public bool IssuedCookie { get; private set; }
    public TestSignIn(UserManager<ApplicationUser> manager, SignInResult outcome) : base(manager, new HttpContextAccessor { HttpContext = new DefaultHttpContext() }, new UserClaimsPrincipalFactory<ApplicationUser>(manager, Microsoft.Extensions.Options.Options.Create(new IdentityOptions())), Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), NullLogger<SignInManager<ApplicationUser>>.Instance, new AuthenticationSchemeProvider(Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions())), new DefaultUserConfirmation<ApplicationUser>()) => this.outcome = outcome;
    public override Task<SignInResult> CheckPasswordSignInAsync(ApplicationUser user, string password, bool lockoutOnFailure) => Task.FromResult(outcome);
    public override Task SignInAsync(ApplicationUser user, bool isPersistent, string? authenticationMethod = null) { IssuedCookie = true; return Task.CompletedTask; }
    public void Dispose() { }
}
sealed class EmptyServices : IServiceProvider { public object? GetService(Type type) => null; }
sealed class PayPalFixtureHandler : HttpMessageHandler
{
    public int Captures { get; private set; }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri!.AbsolutePath.EndsWith("/capture")) Captures++;
        var text = request.RequestUri.AbsolutePath.EndsWith("/token") ? "{\"access_token\":\"fixture\",\"expires_in\":3600}" :
            "{\"id\":\"ORDER-1\",\"status\":\"COMPLETED\",\"purchase_units\":[{\"custom_id\":\"invoice-attempt:fixture\",\"amount\":{\"currency_code\":\"USD\",\"value\":\"14.10\"},\"payments\":{\"captures\":[{\"id\":\"CAPTURE-1\",\"status\":\"COMPLETED\",\"amount\":{\"currency_code\":\"USD\",\"value\":\"14.10\"}}]}}]}";
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text, System.Text.Encoding.UTF8, "application/json") });
    }
}
