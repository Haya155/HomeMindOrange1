using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter"), Authorize(Roles = "ServiceCenter")]
public class ShopController(ApplicationDbContext db, IWebHostEnvironment environment) : Controller
{
    private static string T(string en, string ar) => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? ar : en;
    private async Task<int?> CenterId() => await db.ServiceCenters.Where(c => c.UserId == User.FindFirstValue(ClaimTypes.NameIdentifier)).Select(c => (int?)c.ServiceCenterId).FirstOrDefaultAsync();

    [HttpGet("service-center-products")]
    public async Task<IActionResult> Products()
    {
        var id = await CenterId();
        if (id == null) return NotFound();
        var ratings = await db.ShopProductReviews.AsNoTracking().Where(r => r.ShopProduct.ServiceCenterId == id)
            .GroupBy(r => r.ShopProductId).Select(g => new { Id = g.Key, Count = g.Count(), Average = g.Average(r => (double)r.Rating) })
            .ToDictionaryAsync(x => x.Id, x => new ShopRating(x.Count, x.Average));
        ViewBag.Ratings = ratings;
        return View(await db.ShopProducts.AsNoTracking().Include(p => p.Manufacturer).Where(p => p.ServiceCenterId == id).OrderByDescending(p => p.CreatedAt).ToListAsync());
    }

    [HttpGet("service-center-products/reviews")]
    public async Task<IActionResult> Reviews(int? productId, int page = 1)
    {
        var id = await CenterId();
        if (id == null) return NotFound();
        var query = db.ShopProductReviews.AsNoTracking().Include(r => r.ShopProduct).Where(r => r.ShopProduct.ServiceCenterId == id);
        if (productId.HasValue) query = query.Where(r => r.ShopProductId == productId);
        var count = await query.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (count + 29) / 30));
        ViewBag.Count = count; ViewBag.Page = page; ViewBag.ProductId = productId;
        return View(await query.OrderByDescending(r => r.UpdatedAt).ThenByDescending(r => r.ShopProductReviewId).Skip((page - 1) * 30).Take(30).ToListAsync());
    }

    private async Task LoadBrands(int centerId)
    {
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        ViewBag.Brands = await db.ServiceCenterBrands.AsNoTracking()
        .Where(b => b.ServiceCenterId == centerId).Select(b => b.Manufacturer).OrderBy(m => m.Name).ToListAsync();
    }

    [HttpGet("service-center-products/edit/{id:int?}")]
    public async Task<IActionResult> Edit(int? id)
    {
        var centerId = await CenterId(); if (centerId == null) return NotFound();
        await LoadBrands(centerId.Value);
        if (id == null)
        {
            var brands = ViewBag.Brands as List<Manufacturer> ?? new();
            return View(new ShopProductForm { ManufacturerId = brands.Count == 1 ? brands[0].ManufacturerId : 0 });
        }
        var p = await db.ShopProducts.AsNoTracking().Include(x => x.Gallery).FirstOrDefaultAsync(x => x.ShopProductId == id && x.ServiceCenterId == centerId);
        if (p == null) return NotFound();
        ViewBag.ImagePath = p.ImagePath;
        ViewBag.Gallery = p.Gallery;
        return View(new ShopProductForm { Id = p.ShopProductId, Name = p.Name, Description = p.Description, CategoryId = p.CategoryId, Specifications = p.Specifications, WarrantyMonths = p.WarrantyMonths, ModelNumber = p.ModelNumber, Price = p.Price, DiscountPercent = p.DiscountPercent, Stock = p.Stock, ManufacturerId = p.ManufacturerId, IsPublished = p.IsPublished });
    }

    [HttpPost("service-center-products/edit/{id:int?}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, ShopProductForm form)
    {
        var centerId = await CenterId(); if (centerId == null) return NotFound();
        form.Id = id ?? 0;
        var p = id == null ? new ShopProduct { ServiceCenterId = centerId.Value } : await db.ShopProducts.Include(x => x.Gallery).FirstOrDefaultAsync(x => x.ShopProductId == id && x.ServiceCenterId == centerId);
        if (p == null) return NotFound();
        var authorizedBrands = await db.ServiceCenterBrands.Where(b => b.ServiceCenterId == centerId)
            .Select(b => b.ManufacturerId).ToListAsync();
        if (authorizedBrands.Count == 1)
        {
            form.ManufacturerId = authorizedBrands[0];
            ModelState.Remove(nameof(form.ManufacturerId));
        }
        if (!authorizedBrands.Contains(form.ManufacturerId))
            ModelState.AddModelError(nameof(form.ManufacturerId), T("Choose a brand registered to your agent account.", "اختر علامة مسجلة بحساب الوكيل."));
        if (form.IsPublished && form.CategoryId == null) ModelState.AddModelError(nameof(form.CategoryId), T("Choose a device category before publishing.", "اختر فئة الجهاز قبل نشره."));
        if (form.CategoryId != null && !await db.Categories.AnyAsync(c => c.CategoryId == form.CategoryId)) ModelState.AddModelError(nameof(form.CategoryId), T("Invalid category.", "فئة الجهاز غير صحيحة."));
        if (form.Specifications.Split('\n', StringSplitOptions.RemoveEmptyEntries).Any(line => !line.Contains(':') || line.Split(':', 2).Any(part => string.IsNullOrWhiteSpace(part)))) ModelState.AddModelError(nameof(form.Specifications), T("Write each feature as Name: value on a separate line.", "اكتب كل خاصية بصيغة الاسم: القيمة بسطر مستقل."));
        if (form.Image != null && !await ValidImage(form.Image)) ModelState.AddModelError(nameof(form.Image), T("Choose a JPG, PNG or WebP image up to 5 MB.", "اختر صورة JPG أو PNG أو WebP بحجم لا يتجاوز 5 MB."));
        if (form.GalleryImages.Count > 5 || p.Gallery.Count + form.GalleryImages.Count > 5 || form.GalleryImages.Any(x => x == null))
            ModelState.AddModelError(nameof(form.GalleryImages), T("Maximum 5 additional photos per device.", "الحد الأقصى خمس صور إضافية للجهاز."));
        else foreach (var image in form.GalleryImages)
            if (!await ValidImage(image)) ModelState.AddModelError(nameof(form.GalleryImages), T("Choose JPG, PNG or WebP photos up to 5 MB each.", "اختر صور JPG أو PNG أو WebP بحجم لا يتجاوز 5 MB للصورة."));
        if (form.IsPublished && form.Image == null && p.ImagePath == null) ModelState.AddModelError(nameof(form.Image), T("Add a cover photo before publishing.", "أضف صورة رئيسية قبل النشر."));
        if (Math.Round(form.Price * (100 - form.DiscountPercent) / 100m, 2, MidpointRounding.AwayFromZero) < 0.01m)
            ModelState.AddModelError(nameof(form.Price), T("The discounted price must be at least 0.01 JOD.", "يجب أن يكون السعر بعد الخصم 0.01 دينار على الأقل."));
        if (!ModelState.IsValid)
        {
            await LoadBrands(centerId.Value); ViewBag.ImagePath = p.ImagePath; ViewBag.Gallery = p.Gallery;
            return View(form);
        }
        var saved = new List<string>();
        string? newPath = null;
        try
        {
            foreach (var image in (form.Image == null ? Array.Empty<IFormFile>() : new[] { form.Image! }).Concat(form.GalleryImages))
            {
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                var folder = Path.Combine(environment.WebRootPath, "uploads", "shop");
                Directory.CreateDirectory(folder);
                var path = "/uploads/shop/" + Guid.NewGuid().ToString("N") + ext;
                saved.Add(path);
                await using (var output = System.IO.File.Create(Path.Combine(folder, Path.GetFileName(path))))
                    await image.CopyToAsync(output);
                if (image == form.Image) newPath = path;
                else p.Gallery.Add(new ShopProductImage { ImagePath = path });
            }
        }
        catch
        {
            foreach (var path in saved) System.IO.File.Delete(Path.Combine(environment.WebRootPath, "uploads", "shop", Path.GetFileName(path)));
            throw;
        }
        p.Name = form.Name.Trim(); p.Description = form.Description?.Trim() ?? ""; p.CategoryId = form.CategoryId; p.Specifications = form.Specifications?.Trim() ?? ""; p.WarrantyMonths = form.WarrantyMonths; p.ModelNumber = form.ModelNumber?.Trim();
        p.Price = form.Price; p.DiscountPercent = form.DiscountPercent; p.Stock = form.Stock;
        p.ManufacturerId = form.ManufacturerId; p.IsPublished = form.IsPublished;
        var oldPath = p.ImagePath;
        if (newPath != null) p.ImagePath = newPath;
        if (id == null) db.ShopProducts.Add(p);
        try { await db.SaveChangesAsync(); }
        catch { foreach (var path in saved) System.IO.File.Delete(Path.Combine(environment.WebRootPath, "uploads", "shop", Path.GetFileName(path))); throw; }
        if (newPath != null && oldPath != null && oldPath.StartsWith("/uploads/shop/", StringComparison.Ordinal))
            try { System.IO.File.Delete(Path.Combine(environment.WebRootPath, "uploads", "shop", Path.GetFileName(oldPath))); } catch (IOException) { /* The saved product remains valid if cleanup fails. */ }
        TempData["ShopNotice"] = T("Product saved.", "تم حفظ الجهاز.");
        return RedirectToAction(nameof(Products));
    }

    [HttpPost("service-center-products/images/{id:int}/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveImage(int id, int imageId)
    {
        var center = await CenterId();
        var image = await db.ShopProductImages.Include(i => i.ShopProduct)
            .FirstOrDefaultAsync(i => i.ShopProductImageId == imageId && i.ShopProductId == id && i.ShopProduct.ServiceCenterId == center);
        if (image == null) return NotFound();
        db.ShopProductImages.Remove(image);
        await db.SaveChangesAsync();
        try { System.IO.File.Delete(Path.Combine(environment.WebRootPath, "uploads", "shop", Path.GetFileName(image.ImagePath))); } catch (IOException) { /* Keep the database state authoritative. */ }
        return RedirectToAction(nameof(Edit), new { id });
    }

    private static async Task<bool> ValidImage(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length < 12 || file.Length > 5 * 1024 * 1024 || ext is not (".jpg" or ".jpeg" or ".png" or ".webp")) return false;
        await using var stream = file.OpenReadStream();
        var header = new byte[12]; await stream.ReadExactlyAsync(header);
        return ext switch
        {
            ".jpg" or ".jpeg" => header[0] == 255 && header[1] == 216 && header[2] == 255,
            ".png" => header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
            _ => false
        };
    }

    [HttpGet("service-center-shop-orders")]
    public async Task<IActionResult> Orders()
    {
        var id = await CenterId(); if (id == null) return NotFound();
        return View(await db.ShopOrders.AsNoTracking().Include(o => o.Items).Where(o => o.ServiceCenterId == id && o.Status != "PendingPayment").OrderByDescending(o => o.CreatedAt).Take(200).ToListAsync());
    }

    [HttpPost("service-center-shop-orders/{id:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, string status)
    {
        var center = await CenterId();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var order = await db.ShopOrders.Include(o => o.Items).ThenInclude(i => i.ShopProduct).FirstOrDefaultAsync(o => o.ShopOrderId == id && o.ServiceCenterId == center && o.Status != "PendingPayment");
        if (order == null) return NotFound();
        var next = order.Status switch { "New" => "Preparing", "Preparing" => "Ready", "Ready" => "Delivered", _ => "" };
        if (status != next || next == "" || next == "Delivered" && order.PaymentMethod == "Cash" && order.PaymentStatus != "Paid") return BadRequest();
        order.Status = next;
        if (next == "Delivered") await RegisterPurchasedDevices(order);
        db.Notifications.Add(new Notification { UserId = order.UserId, Title = next == "Delivered" ? "Purchase invoice available" : "Device order update", Message = next == "Delivered" ? $"Order #{order.ShopOrderId} was delivered. Your invoice is ready." : $"Order #{order.ShopOrderId}: {next}.", TargetUrl = next == "Delivered" ? $"/shop/orders/{order.ShopOrderId}/invoice" : "/shop/orders" });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost("service-center-shop-orders/{id:int}/cash"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmCash(int id)
    {
        var center = await CenterId();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var order = await db.ShopOrders.Include(o => o.Items).ThenInclude(i => i.ShopProduct).FirstOrDefaultAsync(o => o.ShopOrderId == id && o.ServiceCenterId == center && o.PaymentMethod == "Cash" && o.Status == "Ready" && o.PaymentStatus == "Pending");
        if (order == null) return BadRequest();
        order.PaymentStatus = "Paid";
        order.Status = "Delivered";
        await RegisterPurchasedDevices(order);
        db.Notifications.Add(new Notification { UserId = order.UserId, Title = "Purchase invoice available", Message = $"Order #{order.ShopOrderId} was delivered and cash received. Your invoice is ready.", TargetUrl = $"/shop/orders/{order.ShopOrderId}/invoice" });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return RedirectToAction(nameof(Orders));
    }

    private async Task RegisterPurchasedDevices(ShopOrder order)
    {
        foreach (var item in order.Items)
        {
            var product = item.ShopProduct;
            // Older listings without a category cannot be mapped safely to a maintenance device.
            if ((item.CategoryId ?? product.CategoryId) == null) continue;
            for (var unit = 1; unit <= item.Quantity; unit++)
            {
                if (await db.Devices.AnyAsync(d => d.ShopOrderItemId == item.ShopOrderItemId && d.ShopOrderUnit == unit)) continue;
                db.Devices.Add(new Device {
                    UserId = order.UserId, Name = item.ProductName, ModelNumber = item.ModelNumber ?? product.ModelNumber,
                    ManufacturerId = item.ManufacturerId > 0 ? item.ManufacturerId : product.ManufacturerId, CategoryId = (item.CategoryId ?? product.CategoryId)!.Value,
                    PurchaseDate = DateTime.UtcNow.Date, PurchasePrice = item.UnitPriceJod,
                    WarrantyEndDate = item.WarrantyMonths is int months ? DateTime.UtcNow.Date.AddMonths(months) : null,
                    WarrantyProvider = item.WarrantyMonths is int ? (await db.ServiceCenters.Where(c => c.ServiceCenterId == order.ServiceCenterId).Select(c => c.Name).SingleAsync()) : null,
                    PurchaseProofPath = $"/shop/orders/{order.ShopOrderId}/invoice",
                    ShopOrderItemId = item.ShopOrderItemId, ShopOrderUnit = unit
                });
            }
        }
    }
}
