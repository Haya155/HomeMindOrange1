using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text;
using System.Text.Json;

internal static class InvoiceSqlTests
{
    // Opt-in only. The provided connection selects an instance; its database is never touched.
    public static async Task RunAsync()
    {
        var configured = Environment.GetEnvironmentVariable("HOMEMIND_TEST_SQL");
        if (string.IsNullOrWhiteSpace(configured)) { Console.WriteLine("SKIP SQL integration tests: HOMEMIND_TEST_SQL is unset."); return; }
        var connection = new SqlConnectionStringBuilder(configured) { InitialCatalog = "HOMEmind_AuditTests_" + Guid.NewGuid().ToString("N"), Pooling = false };
        var failSave = new FailPaymentSave();
        DbContextOptions<ApplicationDbContext> Options(bool fail = false)
        {
            var b = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection.ConnectionString);
            if (fail) b.AddInterceptors(failSave);
            return b.Options;
        }
        await using var owner = new ApplicationDbContext(Options());
        var created = false;
        try
        {
            await owner.Database.EnsureCreatedAsync(); created = true;
            var customer = new ApplicationUser { Id = "customer", UserName = "customer", EmailConfirmed = true };
            var technician = new Technician { User = new ApplicationUser { Id = "technician", UserName = "technician" }, TechnicianType = "Independent", IsApproved = true };
            var device = new Device { Name = "Test washer", User = customer, Category = new Category { Name = "Laundry" }, Manufacturer = new Manufacturer { Name = "Test" } };
            var request = new ServiceRequest { Device = device, User = customer, Technician = technician, RequestStatus = "AwaitingPayment" };
            var invoice = new ServiceInvoice { ServiceRequest = request, TotalAmount = 10m };
            owner.ServiceInvoices.Add(invoice); await owner.SaveChangesAsync();
            int id = request.ServiceRequestId;
            var transport = new PaymentTransport();
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PayPal:ClientId"] = "test", ["PayPal:Secret"] = "test" }).Build();
            InvoiceCheckoutService Service(ApplicationDbContext db) => new(db, new PayPalService(new HttpClient(transport, disposeHandler: false), config));
            void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
            await using (var db = new ApplicationDbContext(Options()))
            {
                var result = await Service(db).StartAsync(id, "someone-else", false, "https://example.invalid/return", "https://example.invalid/cancel");
                Assert(!result.Success && transport.Captures == 0, "Non-owner must not start a payment.");
            }
            await using (var db = new ApplicationDbContext(Options()))
            {
                Assert(!(await Service(db).StartAsync(id, "customer", false, "https://example.invalid/return", "https://example.invalid/cancel")).Success, "Unsigned invoice cannot initiate payment.");
                Assert((await Service(db).StartAsync(id, "customer", false, "https://example.invalid/return", "https://example.invalid/cancel", "Customer Test")).Success, "Order must be reserved before approval.");
            }
            await using (var db = new ApplicationDbContext(Options()))
                Assert(!(await Service(db).CashAsync(id, "customer", false)).Success, "Cash must be blocked while PayPal is open.");
            await using (var db = new ApplicationDbContext(Options()))
                Assert(!(await Service(db).CompleteAsync(id, "customer", false, "unknown-order")).Success && transport.Captures == 0, "Unbound token must never be captured.");
            failSave.Armed = true;
            try
            {
                await using var db = new ApplicationDbContext(Options(true));
                await Service(db).CompleteAsync(id, "customer", false, "ORDER-1");
                throw new Exception("The simulated local save failure did not run.");
            }
            catch (DbUpdateException) { }
            Assert(transport.Captures == 1, "The external capture should have succeeded before the simulated SQL failure.");
            async Task<InvoiceCheckoutService.Result> Retry()
            {
                await using var db = new ApplicationDbContext(Options());
                return await Service(db).CompleteAsync(id, "customer", false, "ORDER-1");
            }
            var results = await Task.WhenAll(Retry(), Retry());
            Assert(results.All(r => r.Success) && transport.Captures == 1, "Concurrent retries must reconcile one capture, not charge again.");
            await using (var db = new ApplicationDbContext(Options()))
            {
                Assert(await db.ServiceRequests.AnyAsync(r => r.ServiceRequestId == id && r.RequestStatus == "AwaitingPayment"), "Verified PayPal payment must await technician signature.");
                Assert(await db.ServiceInvoices.AnyAsync(i => i.ServiceRequestId == id && i.CustomerSignature == "Customer Test" && i.CustomerSignedAt != null && i.TechnicianSignedAt == null), "Customer signature must be recorded separately.");
                Assert(await db.Payments.CountAsync(p => p.ServiceRequestId == id && p.PaymentStatus == "Paid") == 1, "Only one local payment is allowed.");
                Assert(await db.InvoicePaymentAttempts.CountAsync(p => p.ServiceRequestId == id && p.State == "Completed" && p.CaptureId == "CAPTURE-1") == 1, "Capture reference must persist.");
                Assert(!(await Service(db).CashAsync(id, "customer", false)).Success, "Paid invoice cannot be paid by cash again.");
                await MaintenanceSettlement.CloseAsync(db, id, DateTime.UtcNow);
                Assert(await db.ServiceRequests.AnyAsync(r => r.ServiceRequestId == id && r.RequestStatus == "AwaitingPayment"), "Settlement must not bypass missing technician signature.");
                var signedInvoice = await db.ServiceInvoices.SingleAsync(i => i.ServiceRequestId == id);
                signedInvoice.TechnicianSignature = "Technician Test";
                signedInvoice.TechnicianSignedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                await MaintenanceSettlement.CloseAsync(db, id, DateTime.UtcNow);
                await db.SaveChangesAsync();
                Assert(await db.ServiceRequests.AnyAsync(r => r.ServiceRequestId == id && r.RequestStatus == "Completed"), "Both signatures and payment permit final closure.");

            }
            Console.WriteLine("PASS SQL: ownership, cash exclusion, token binding, capture recovery, concurrent callbacks, unique payment.");
        }
        finally { if (created) await owner.Database.EnsureDeletedAsync(); }
    }
    private sealed class FailPaymentSave : SaveChangesInterceptor
    {
        public bool Armed;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (Armed && eventData.Context!.ChangeTracker.Entries<Payment>().Any(e => e.State == EntityState.Added))
            { Armed = false; throw new DbUpdateException("Simulated post-capture local failure."); }
            return ValueTask.FromResult(result);
        }
    }
    private sealed class PaymentTransport : HttpMessageHandler
    {
        private bool captured;
        private string custom = "";
        public int Captures { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            object body;
            if (path.EndsWith("/token")) body = new { access_token = "fixture", expires_in = 3600 };
            else if (path == "/v2/checkout/orders")
            {
                using var doc = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
                custom = doc.RootElement.GetProperty("purchase_units")[0].GetProperty("custom_id").GetString()!;
                body = new { id = "ORDER-1", links = new[] { new { rel = "approve", href = "https://example.invalid/approval" } } };
            }
            else
            {
                if (path.EndsWith("/capture")) { captured = true; Captures++; }
                var amount = new { currency_code = "USD", value = "14.10" };
                body = new { id = "ORDER-1", status = captured ? "COMPLETED" : "APPROVED", purchase_units = new[] { new { custom_id = custom, amount, payments = new { captures = captured ? new object[] { new { id = "CAPTURE-1", status = "COMPLETED", amount } } : Array.Empty<object>() } } } };
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
        }
    }
}
