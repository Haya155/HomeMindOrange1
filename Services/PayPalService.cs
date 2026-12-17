using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace HomeMindOrange1.Services;

/// <summary>PayPal Orders v2 client (sandbox or live, chosen by PayPal:BaseUrl). Secrets come from configuration only.</summary>
public class PayPalService(HttpClient http, IConfiguration config)
{
    public record Order(string Id, string ApproveUrl);
    public record Capture(bool Completed, string Status, string Currency, decimal Value, string? CustomId, string? CaptureId);

    public bool IsConfigured => !string.IsNullOrWhiteSpace(config["PayPal:ClientId"]) && !string.IsNullOrWhiteSpace(config["PayPal:Secret"]);
    public decimal JodToUsd => decimal.TryParse(config["PayPal:JodToUsd"], NumberStyles.Number, CultureInfo.InvariantCulture, out var r) && r > 0 ? r : 1.41m;
    public decimal ToUsd(decimal jod) => Math.Round(jod * JodToUsd, 2, MidpointRounding.AwayFromZero);

    private string Base => (config["PayPal:BaseUrl"] ?? "https://api-m.sandbox.paypal.com").TrimEnd('/');
    private string? _token; private DateTime _tokenUntil;

    private async Task<string> TokenAsync(CancellationToken ct)
    {
        if (_token != null && DateTime.UtcNow < _tokenUntil) return _token;
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config["PayPal:ClientId"]}:{config["PayPal:Secret"]}"));
        using var req = new HttpRequestMessage(HttpMethod.Post, Base + "/v1/oauth2/token")
        { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" }) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        _token = doc.RootElement.GetProperty("access_token").GetString()!;
        _tokenUntil = DateTime.UtcNow.AddSeconds(Math.Max(60, doc.RootElement.GetProperty("expires_in").GetInt32() - 60));
        return _token;
    }

    private async Task<JsonDocument> PostAsync(string path, object? body, string requestId, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, Base + path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(ct));
        req.Headers.Add("PayPal-Request-Id", requestId); // makes retries safe (idempotent)
        req.Headers.Add("Prefer", "return=representation"); // full order details in the response
        req.Content = new StringContent(body == null ? "{}" : JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var res = await http.SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) throw new HttpRequestException($"PayPal {(int)res.StatusCode}: {text}");
        return JsonDocument.Parse(text);
    }

    public async Task<Order> CreateOrderAsync(decimal usd, string customId, string description, string returnUrl, string cancelUrl, CancellationToken ct = default)
    {
        var units = new[] { new { custom_id = customId, description, amount = new { currency_code = "USD", value = usd.ToString("0.00", CultureInfo.InvariantCulture) } } };
        var body = new
        {
            intent = "CAPTURE",
            purchase_units = units,
            payment_source = new { paypal = new { experience_context = new { brand_name = "HOMEmind", user_action = "PAY_NOW", return_url = returnUrl, cancel_url = cancelUrl } } }
        };
        using var doc = await PostAsync("/v2/checkout/orders", body, "create-" + customId, ct);
        var root = doc.RootElement;
        string? approve = null;
        foreach (var l in root.GetProperty("links").EnumerateArray())
            if (l.GetProperty("rel").GetString() is "payer-action" or "approve") { approve = l.GetProperty("href").GetString(); break; }
        return new Order(root.GetProperty("id").GetString()!, approve ?? throw new InvalidOperationException("PayPal returned no approval link."));
    }

    public async Task<Capture> CaptureOrderAsync(string orderId, CancellationToken ct = default)
    {
        using var doc = await PostAsync($"/v2/checkout/orders/{Uri.EscapeDataString(orderId)}/capture", null, "capture-" + orderId, ct);
        var root = doc.RootElement;
        var status = root.GetProperty("status").GetString() ?? "";
        var unit = root.GetProperty("purchase_units")[0];
        string? customId = unit.TryGetProperty("custom_id", out var c) ? c.GetString() : null;
        string cur = ""; decimal val = 0; string? capId = null; var capStatus = "";
        if (unit.TryGetProperty("payments", out var pay) && pay.TryGetProperty("captures", out var caps) && caps.GetArrayLength() > 0)
        {
            var cap = caps[0];
            capId = cap.GetProperty("id").GetString(); capStatus = cap.GetProperty("status").GetString() ?? "";
            if (cap.TryGetProperty("custom_id", out var cc)) customId = cc.GetString(); // PayPal returns it on the capture
            cur = cap.GetProperty("amount").GetProperty("currency_code").GetString() ?? "";
            val = decimal.Parse(cap.GetProperty("amount").GetProperty("value").GetString()!, CultureInfo.InvariantCulture);
        }
        return new Capture(status == "COMPLETED" && capStatus == "COMPLETED", status, cur, val, customId, capId);
    }
}