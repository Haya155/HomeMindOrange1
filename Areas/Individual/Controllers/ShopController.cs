using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Individual.Controllers;

[Area("Individual"), Authorize(Roles = "Individual")]
public class ShopController(ApplicationDbContext db, PayPalService paypal, ILogger<ShopController> logger, OllamaService ollama, AISubscriptionService subscriptions) : Controller
{
    private static string T(string en, string ar) => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? ar : en;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<ShopProduct> Available => db.ShopProducts.AsNoTracking().Where(p => p.IsPublished && p.Stock > 0 && p.ServiceCenter.IsApproved && !p.ServiceCenter.IsRejected && p.ServiceCenter.Brands.Any(b => b.ManufacturerId == p.ManufacturerId));

    [HttpGet("shop")]
    public async Task<IActionResult> Index(int? agent, int? brand, int? category, decimal? min, decimal? max, string? q, string sort = "new", int page = 1)
    {
        if (page < 1) page = 1;
        var available = Available;
        var products = available;
        if (agent > 0) products = products.Where(p => p.ServiceCenterId == agent);
        if (category > 0) products = products.Where(p => p.CategoryId == category);
        if (brand > 0) products = products.Where(p => p.ManufacturerId == brand);
        if (min >= 0) products = products.Where(p => p.Price * (100 - p.DiscountPercent) / 100m >= min);
        if (max >= 0) products = products.Where(p => p.Price * (100 - p.DiscountPercent) / 100m <= max);
        if (!string.IsNullOrWhiteSpace(q)) { q = q.Trim(); if (q.Length > 80) q = q[..80]; products = products.Where(p => p.Name.Contains(q) || p.ModelNumber != null && p.ModelNumber.Contains(q)); }
        products = sort switch
        {
            "low" => products.OrderBy(p => p.Price * (100 - p.DiscountPercent) / 100m),
            "high" => products.OrderByDescending(p => p.Price * (100 - p.DiscountPercent) / 100m),
            _ => products.OrderByDescending(p => p.CreatedAt)
        };
        
        ViewBag.Brands = await db.Manufacturers.AsNoTracking().Where(m => db.ShopProducts.Any(p => p.ManufacturerId == m.ManufacturerId && p.IsPublished && p.Stock > 0 && p.ServiceCenter.IsApproved && !p.ServiceCenter.IsRejected && p.ServiceCenter.Brands.Any(b => b.ManufacturerId == m.ManufacturerId))).OrderBy(m => m.Name).ToListAsync();
        ViewBag.Categories = await db.Categories.AsNoTracking().Where(c => available.Any(p => p.CategoryId == c.CategoryId)).OrderBy(c => c.Name).ToListAsync();
        ViewBag.Agents = await db.ServiceCenters.AsNoTracking().Where(c => available.Any(p => p.ServiceCenterId == c.ServiceCenterId)).OrderBy(c => c.Name).ToListAsync();
        ViewBag.Category = category;
        var count = await products.CountAsync();
        page = Math.Min(page, Math.Max(1, (count + 17) / 18));
        ViewBag.FavoriteIds = await db.ShopFavorites.AsNoTracking().Where(f => f.UserId == UserId).Select(f => f.ShopProductId).ToListAsync();
        ViewBag.Count = count; ViewBag.Page = page; ViewBag.HasNext = page * 18 < count;
        ViewBag.Agent = agent; ViewBag.Brand = brand; ViewBag.Min = min; ViewBag.Max = max; ViewBag.Query = q; ViewBag.Sort = sort;
        var rows = await products.Include(p => p.ServiceCenter).Include(p => p.Manufacturer).Skip((page - 1) * 18).Take(18).ToListAsync();
        var ids = rows.Select(p => p.ShopProductId).ToList();
        ViewBag.Ratings = await db.ShopProductReviews.AsNoTracking().Where(r => ids.Contains(r.ShopProductId))
            .GroupBy(r => r.ShopProductId).Select(g => new { Id = g.Key, Count = g.Count(), Average = g.Average(r => (double)r.Rating) })
            .ToDictionaryAsync(x => x.Id, x => new ShopRating(x.Count, x.Average));
        return View(rows);
    }

    [HttpGet("shop/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var eligible = await Purchased(id);
        var p = await db.ShopProducts.AsNoTracking().Where(p => p.ShopProductId == id &&
            (eligible || (p.IsPublished && p.ServiceCenter.IsApproved && !p.ServiceCenter.IsRejected && p.ServiceCenter.Brands.Any(b => b.ManufacturerId == p.ManufacturerId))))
            .Include(p => p.ServiceCenter).Include(p => p.Manufacturer).Include(p => p.Category).Include(p => p.Gallery).FirstOrDefaultAsync(p => p.ShopProductId == id);
        if (p == null) return NotFound();
        ViewBag.IsFavorite = await db.ShopFavorites.AnyAsync(f => f.UserId == UserId && f.ShopProductId == id);
        ViewBag.CanBuy = await Available.AnyAsync(x => x.ShopProductId == id);
        ViewBag.CanReview = eligible;
        ViewBag.MyReview = await db.ShopProductReviews.AsNoTracking().FirstOrDefaultAsync(r => r.ShopProductId == id && r.UserId == UserId);
        var reviews = db.ShopProductReviews.AsNoTracking().Where(r => r.ShopProductId == id);
        ViewBag.ReviewCount = await reviews.CountAsync();
        ViewBag.Average = await reviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0d;
        ViewBag.Reviews = await reviews.OrderByDescending(r => r.UpdatedAt).Take(50).ToListAsync();
        return View(p);
    }

    private Task<bool> Purchased(int id) => db.ShopOrderItems.AnyAsync(i => i.ShopProductId == id &&
        i.ShopOrder.UserId == UserId && i.ShopOrder.Status == "Delivered" && i.ShopOrder.PaymentStatus == "Paid");

    [HttpPost("shop/{id:int}/review"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, int rating, string? comment)
    {
        if (rating is < 1 or > 5 || (comment?.Length ?? 0) > 1000 || !ModelState.IsValid) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await Purchased(id)) return Forbid();
        var review = await db.ShopProductReviews.SingleOrDefaultAsync(r => r.ShopProductId == id && r.UserId == UserId);
        var isNew = review == null;
        if (review == null)
        {
            review = new ShopProductReview { ShopProductId = id, UserId = UserId };
            db.ShopProductReviews.Add(review);
        }
        review.Rating = rating; review.Comment = comment?.Trim() ?? ""; review.UpdatedAt = DateTime.UtcNow;
        var agentId = await db.ShopProducts.Where(p => p.ShopProductId == id).Select(p => p.ServiceCenter.UserId).SingleAsync();
        db.Notifications.Add(new Notification { UserId = agentId, Title = "Product review", Message = isNew ? "A verified buyer reviewed your product." : "A verified buyer updated their product review.", TargetUrl = "/service-center-products/reviews?productId=" + id });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        TempData["ShopNotice"] = T("Your review has been saved.", "تم حفظ تقييمك.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("shop/favorites")]
    public async Task<IActionResult> Favorites()
    {
        var ids = await db.ShopFavorites.AsNoTracking().Where(f => f.UserId == UserId).Select(f => f.ShopProductId).ToListAsync();
        ViewBag.FavoriteIds = ids;
        return View(await Available.Include(p => p.Manufacturer).Include(p => p.ServiceCenter)
            .Where(p => ids.Contains(p.ShopProductId)).OrderByDescending(p => p.CreatedAt).ToListAsync());
    }

    [HttpPost("shop/favorites/toggle"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFavorite(int productId, string? returnUrl)
    {
        var favorite = await db.ShopFavorites.FirstOrDefaultAsync(f => f.UserId == UserId && f.ShopProductId == productId);
        if (favorite != null) db.ShopFavorites.Remove(favorite);
        else if (await Available.AnyAsync(p => p.ShopProductId == productId)) db.ShopFavorites.Add(new ShopFavorite { UserId = UserId, ShopProductId = productId });
        else return NotFound();
        await db.SaveChangesAsync();
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    private async Task<List<ShopProduct>> ComparisonProductsAsync(int[]? ids)
    {
        if (ids == null || ids.Length < 2 || ids.Length > 4 || ids.Distinct().Count() != ids.Length)
            return new();
        var products = await Available.Include(p => p.Category).Include(p => p.Manufacturer).Include(p => p.ServiceCenter)
            .Where(p => ids.Contains(p.ShopProductId)).ToListAsync();
        if (products.Count != ids.Length || products.Any(p => p.CategoryId == null || p.CategoryId != products[0].CategoryId))
            return new();
        return products.OrderBy(p => Array.IndexOf(ids, p.ShopProductId)).ToList();
    }

    [HttpGet("shop/compare")]
    public async Task<IActionResult> Compare([FromQuery] int[] ids)
    {
        var products = await ComparisonProductsAsync(ids);
        if (products.Count < 2)
        {
            TempData["ShopNotice"] = T("Choose 2 to 4 available devices from the same category.", "اختر جهازين إلى أربعة متاحين من نفس الفئة للمقارنة.");
            return RedirectToAction(nameof(Index));
        }
        return View(products);
    }

    public sealed record ComparisonInput(int[]? Ids, string? Priority, decimal? Budget);

    [HttpPost("shop/compare/ai"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CompareAi([FromBody] ComparisonInput? input)
    {
        if (!ModelState.IsValid || input == null || input.Budget is <= 0 or > 1000000 ||
            input.Priority is not ("balanced" or "price" or "warranty" or "features"))
            return BadRequest(new { message = T("Check your priority and budget.", "تحقق من الأولوية والميزانية.") });
        var products = await ComparisonProductsAsync(input.Ids);
        if (products.Count < 2)
            return BadRequest(new { message = T("The selected products are no longer available for comparison. Return to the shop.", "الأجهزة المختارة لم تعد متاحة للمقارنة. عد إلى المتجر.") });
        var eligible = products.Where(p => !input.Budget.HasValue || p.CurrentPrice <= input.Budget.Value).ToList();
        if (eligible.Count == 0)
            return BadRequest(new { message = T("None of the selected devices fits your budget.", "لا يوجد جهاز من الأجهزة المختارة ضمن ميزانيتك.") });

        var usage = await subscriptions.TryUseAsync(UserId, AIFeature.ShopComparison);
        if (!usage.Allowed)
            return StatusCode(429, new { message = T("Your daily AI limit has been reached. You can still use the comparison table.", "وصلت للحد اليومي للذكاء الاصطناعي. يمكنك متابعة استخدام جدول المقارنة.") });

        try
        {
            var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
            var result = await ShopAiComparison.AnalyzeAsync(ollama, products, eligible, input.Priority!, input.Budget, arabic);
            return Json(result);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            await subscriptions.RefundAsync(UserId, usage.UsageId);
            logger.LogWarning("Shop AI comparison unavailable ({ExceptionType}).", ex.GetType().Name);
            return StatusCode(503, new { message = T("AI comparison is unavailable. Try again later. No AI message was charged.", "تعذرت المقارنة بالذكاء الاصطناعي. حاول مجددًا لاحقًا. لم تُخصم رسالة.") });
        }
    }

    [HttpGet("shop/cart")]
    public async Task<IActionResult> Cart()
    {
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == UserId);
        ViewBag.RecipientName = user.FullName;
        ViewBag.Phone = user.PhoneNumber;
        ViewBag.City = user.City;
        return View(await db.ShopCartItems.AsNoTracking().Include(i => i.ShopProduct).ThenInclude(p => p.ServiceCenter)
            .Where(i => i.UserId == UserId).OrderBy(i => i.ShopCartItemId).ToListAsync());
    }

    [HttpPost("shop/cart/add"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        if (quantity is < 1 or > 20) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var product = await Available.FirstOrDefaultAsync(p => p.ShopProductId == productId);
        if (product == null) return NotFound();
        var cart = await db.ShopCartItems.Where(i => i.UserId == UserId).Include(i => i.ShopProduct).ToListAsync();
        if (cart.Any(i => i.ShopProduct.ServiceCenterId != product.ServiceCenterId))
        { TempData["ShopNotice"] = T("Complete your current agent's order before adding products from another agent.", "أكمل طلب الوكيل الحالي قبل إضافة أجهزة من وكيل آخر."); return RedirectToAction(nameof(Cart)); }
        var item = cart.FirstOrDefault(i => i.ShopProductId == productId);
        if ((item?.Quantity ?? 0) + quantity > product.Stock || (item?.Quantity ?? 0) + quantity > 20) { TempData["ShopNotice"] = T("Requested quantity exceeds available stock or the 20-item limit.", "الكمية المطلوبة تتجاوز المخزون أو حد 20 قطعة."); return RedirectToAction(nameof(Cart)); }
        if (item == null) db.ShopCartItems.Add(new ShopCartItem { UserId = UserId, ShopProductId = productId, Quantity = quantity });
        else item.Quantity += quantity;
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost("shop/cart/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        var item = await db.ShopCartItems.FirstOrDefaultAsync(i => i.UserId == UserId && i.ShopProductId == productId);
        if (item != null) { db.ShopCartItems.Remove(item); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost("shop/cart/quantity"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Quantity(int productId, int quantity)
    {
        if (quantity is < 1 or > 20) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.ShopCartItems.Include(i => i.ShopProduct)
            .FirstOrDefaultAsync(i => i.UserId == UserId && i.ShopProductId == productId);
        if (item == null) return NotFound();
        if (quantity > item.ShopProduct.Stock)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return BadRequest(T("Requested quantity exceeds available stock.", "الكمية المطلوبة أكبر من المخزون المتوفر."));
            TempData["ShopNotice"] = T("Requested quantity exceeds available stock.", "الكمية المطلوبة أكبر من المخزون المتوفر.");
        }
        else
        {
            item.Quantity = quantity;
            await db.SaveChangesAsync(); await tx.CommitAsync();
        }
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var cart = await db.ShopCartItems.AsNoTracking().Include(i => i.ShopProduct).Where(i => i.UserId == UserId).ToListAsync();
            return Json(new { quantity = item.Quantity, lineTotal = (item.Quantity * item.ShopProduct.CurrentPrice).ToString("0.00"),
                total = cart.Sum(i => i.Quantity * i.ShopProduct.CurrentPrice).ToString("0.00"), count = cart.Sum(i => i.Quantity) });
        }
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost("shop/checkout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(string recipientName, string phone, string city, string deliveryAddress, string paymentMethod)
    {
        if (string.IsNullOrWhiteSpace(recipientName) || recipientName.Length > 160 || string.IsNullOrWhiteSpace(phone) || phone.Length > 40 ||
            string.IsNullOrWhiteSpace(city) || city.Trim().Length > 100 || string.IsNullOrWhiteSpace(deliveryAddress) || deliveryAddress.Trim().Length < 8 || city.Trim().Length + deliveryAddress.Trim().Length + 3 > 500 || paymentMethod is not ("Cash" or "PayPal"))
        { TempData["ShopNotice"] = T("Enter a valid recipient, phone, address and payment method.", "أدخل اسم المستلم ورقم الهاتف والعنوان وطريقة الدفع بشكل صحيح."); return RedirectToAction(nameof(Cart)); }
        if (paymentMethod == "PayPal" && !paypal.IsConfigured) { TempData["ShopNotice"] = T("PayPal is not available yet.", "خدمة PayPal غير متاحة حاليًا."); return RedirectToAction(nameof(Cart)); }
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var cart = await db.ShopCartItems.Include(i => i.ShopProduct).ThenInclude(p => p.ServiceCenter).Where(i => i.UserId == UserId).ToListAsync();
        if (cart.Any(i => i.ShopProduct.CategoryId == null))
        { TempData["ShopNotice"] = T("An agent must add the device category before checkout. Please try again later.", "يجب أن يحدد الوكيل فئة الجهاز قبل الشراء. حاول لاحقًا."); return RedirectToAction(nameof(Cart)); }
        var brands = cart.Count == 0 ? new List<int>() : await db.ServiceCenterBrands.Where(b => b.ServiceCenterId == cart[0].ShopProduct.ServiceCenterId).Select(b => b.ManufacturerId).ToListAsync();
        if (cart.Count == 0 || cart.Count > 30 || cart.Any(i => i.Quantity < 1 || i.Quantity > 20 || i.Quantity > i.ShopProduct.Stock || i.ShopProduct.CurrentPrice < 0.01m || !i.ShopProduct.IsPublished || !i.ShopProduct.ServiceCenter.IsApproved || i.ShopProduct.ServiceCenter.IsRejected || !brands.Contains(i.ShopProduct.ManufacturerId)) || cart.Select(i => i.ShopProduct.ServiceCenterId).Distinct().Count() != 1)
        { TempData["ShopNotice"] = T("Your cart changed. Check stock and agent before checkout.", "تغيّرت السلة. تأكد من المخزون والوكيل قبل تأكيد الطلب."); return RedirectToAction(nameof(Cart)); }
        var order = new ShopOrder
        {
            ServiceCenterId = cart[0].ShopProduct.ServiceCenterId, UserId = UserId,
            RecipientName = recipientName.Trim(), Phone = phone.Trim(), DeliveryAddress = city.Trim() + " — " + deliveryAddress.Trim(),
            PaymentMethod = paymentMethod, Status = paymentMethod == "PayPal" ? "PendingPayment" : "New",
            PaymentStatus = "Pending",
            Items = cart.Select(i => new ShopOrderItem { ShopProductId = i.ShopProductId, ProductName = i.ShopProduct.Name, Quantity = i.Quantity, UnitPriceJod = i.ShopProduct.CurrentPrice, CategoryId = i.ShopProduct.CategoryId, ManufacturerId = i.ShopProduct.ManufacturerId, ModelNumber = i.ShopProduct.ModelNumber, WarrantyMonths = i.ShopProduct.WarrantyMonths }).ToList()
        };
        order.TotalJod = order.Items.Sum(i => i.UnitPriceJod * i.Quantity);
        if (paymentMethod == "PayPal") order.PayPalAmountUsd = paypal.ToUsd(order.TotalJod);
        foreach (var i in cart) i.ShopProduct.Stock -= i.Quantity;
        db.ShopOrders.Add(order); db.ShopCartItems.RemoveRange(cart);
        await db.SaveChangesAsync();
        if (paymentMethod == "Cash")
        {
            db.Notifications.Add(new Notification { UserId = cart[0].ShopProduct.ServiceCenter.UserId, Title = "New device order", Message = $"Order #{order.ShopOrderId} is waiting for preparation.", TargetUrl = "/service-center-shop-orders" });
            db.Notifications.Add(new Notification { UserId = UserId, Title = "Device order received", Message = $"Order #{order.ShopOrderId} was sent to the agent.", TargetUrl = "/shop/orders" });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return paymentMethod == "Cash" ? RedirectToAction(nameof(Orders)) : await StartPayPal(order.ShopOrderId);
    }

    [HttpGet("shop/orders")]
    public async Task<IActionResult> Orders() => View(await db.ShopOrders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.ShopProduct)
        .Include(o => o.ServiceCenter).Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAt).Take(100).ToListAsync());

    [HttpGet("shop/orders/{id:int}/invoice")]
    public async Task<IActionResult> Invoice(int id)
    {
        var order = await db.ShopOrders.AsNoTracking().Include(o => o.Items).Include(o => o.ServiceCenter)
            .FirstOrDefaultAsync(o => o.ShopOrderId == id && o.UserId == UserId && o.Status == "Delivered" && o.PaymentStatus == "Paid");
        return order == null ? NotFound() : View(order);
    }

    [HttpPost("shop/orders/{id:int}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ShopOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.ShopOrderId == id && o.UserId == UserId &&
            o.PaymentMethod == "Cash" && o.PaymentStatus == "Pending" && o.Status == "New");
        if (order == null) return BadRequest();
        foreach (var item in order.Items)
        {
            var product = await db.ShopProducts.FirstAsync(p => p.ShopProductId == item.ShopProductId);
            product.Stock += item.Quantity;
        }
        order.Status = "Cancelled";
        await db.SaveChangesAsync(); await tx.CommitAsync();
        TempData["ShopNotice"] = T("Order cancelled.", "تم إلغاء الطلب.");
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost("shop/orders/{id:int}/paypal"), ValidateAntiForgeryToken]
    public Task<IActionResult> PayPal(int id) => StartPayPal(id);

    private async Task<IActionResult> StartPayPal(int id)
    {
        var order = await db.ShopOrders.FirstOrDefaultAsync(o => o.ShopOrderId == id && o.UserId == UserId && o.PaymentMethod == "PayPal" && o.Status == "PendingPayment");
        if (order == null) return NotFound();
        if (!paypal.IsConfigured) { TempData["ShopNotice"] = T("PayPal is not available yet.", "خدمة PayPal غير متاحة حاليًا."); return RedirectToAction(nameof(Orders)); }
        if (order.PayPalOrderId != null)
        {
            try
            {
                var remote = await paypal.GetOrderAsync(order.PayPalOrderId);
                if (remote.Status == "CREATED" && !string.IsNullOrWhiteSpace(order.PayPalApproveUrl)) return Redirect(order.PayPalApproveUrl);
            }
            catch (HttpRequestException ex) { logger.LogError(ex, "Cannot inspect PayPal order {OrderId}", id); }
            return await Reconcile(order);
        }
        try
        {
            var result = await paypal.CreateOrderAsync(order.PayPalAmountUsd!.Value, "shop-" + order.ShopOrderId, "HOMEmind device order #" + order.ShopOrderId,
                Url.Action(nameof(PayPalReturn), "Shop", new { area = "Individual", id }, Request.Scheme)!,
                Url.Action(nameof(Orders), "Shop", new { area = "Individual" }, Request.Scheme)!);
            order.PayPalOrderId = result.Id;
            order.PayPalApproveUrl = result.ApproveUrl;
            await db.SaveChangesAsync();
            return Redirect(result.ApproveUrl);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or DbUpdateException)
        {
            logger.LogError(ex, "Shop PayPal creation failed for order {OrderId}", id);
            TempData["ShopNotice"] = T("Could not start PayPal. Your order is saved; retry from My Orders.", "تعذر بدء PayPal. طلبك محفوظ؛ حاول مرة أخرى من طلباتي.");
            return RedirectToAction(nameof(Orders));
        }
    }

    [HttpGet("shop/orders/{id:int}/paypal-return")]
    public async Task<IActionResult> PayPalReturn(int id, string token)
    {
        var order = await db.ShopOrders.FirstOrDefaultAsync(o => o.ShopOrderId == id && o.UserId == UserId && o.PaymentMethod == "PayPal");
        if (order == null) return NotFound();
        if (order.PayPalOrderId != token) return BadRequest();
        return await Reconcile(order);
    }

    private async Task<IActionResult> Reconcile(ShopOrder order)
    {
        if (order.Status != "PendingPayment") return RedirectToAction(nameof(Orders));
        try
        {
            var remote = await paypal.GetOrderAsync(order.PayPalOrderId!);
            if (remote.CustomId != "shop-" + order.ShopOrderId || remote.Currency != "USD" || remote.Value != order.PayPalAmountUsd)
                throw new InvalidOperationException("PayPal order amount or reference mismatch.");
            var capture = remote.HasCaptures ? remote.Capture : remote.Status == "APPROVED" ? await paypal.CaptureOrderAsync(order.PayPalOrderId!) : null;
            if (capture == null) { TempData["ShopNotice"] = T("Approval pending. Resume your PayPal payment from My Orders.", "الموافقة على الدفع لم تكتمل. تابع من طلباتي."); return RedirectToAction(nameof(Orders)); }
            if (!capture.Completed || capture.Currency != "USD" || capture.Value != order.PayPalAmountUsd || capture.CustomId != "shop-" + order.ShopOrderId || capture.CaptureId == null)
                throw new InvalidOperationException("PayPal capture requires verification.");
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var fresh = await db.ShopOrders.FirstAsync(o => o.ShopOrderId == order.ShopOrderId && o.UserId == UserId);
            if (fresh.Status == "PendingPayment")
            {
                fresh.PayPalCaptureId = capture.CaptureId; fresh.PaymentStatus = "Paid"; fresh.Status = "New";
                var agentUserId = await db.ServiceCenters.Where(c => c.ServiceCenterId == fresh.ServiceCenterId).Select(c => c.UserId).SingleAsync();
                db.Notifications.Add(new Notification { UserId = agentUserId, Title = "New paid device order", Message = $"Order #{fresh.ShopOrderId} has been paid by PayPal.", TargetUrl = "/service-center-shop-orders" });
                db.Notifications.Add(new Notification { UserId = UserId, Title = "Device payment confirmed", Message = $"Order #{fresh.ShopOrderId} is with the agent.", TargetUrl = "/shop/orders" });
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            TempData["ShopNotice"] = T("Payment confirmed. Your agent received the order.", "تم تأكيد الدفع ووصل طلبك للوكيل.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or DbUpdateException)
        {
            logger.LogError(ex, "Shop PayPal confirmation requires attention for order {OrderId}", order.ShopOrderId);
            TempData["ShopNotice"] = T("Payment needs verification. Do not start another payment; retry from My Orders or contact support.", "الدفع يحتاج تحققًا. لا تبدأ عملية دفع جديدة؛ أعد التحقق من طلباتي أو تواصل مع الدعم.");
        }
        return RedirectToAction(nameof(Orders));
    }
}
