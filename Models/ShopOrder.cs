using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Models;

public class ShopOrder
{
    public int ShopOrderId { get; set; }
    public int ServiceCenterId { get; set; }
    public ServiceCenter ServiceCenter { get; set; } = null!;
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, StringLength(160)] public string RecipientName { get; set; } = "";
    [Required, StringLength(40)] public string Phone { get; set; } = "";
    [Required, StringLength(500)] public string DeliveryAddress { get; set; } = "";
    public decimal TotalJod { get; set; }
    [StringLength(20)] public string PaymentMethod { get; set; } = "Cash";
    [StringLength(24)] public string PaymentStatus { get; set; } = "Pending";
    [StringLength(24)] public string Status { get; set; } = "New";
    [StringLength(100)] public string? PayPalOrderId { get; set; }
    [StringLength(1000)] public string? PayPalApproveUrl { get; set; }
    [StringLength(100)] public string? PayPalCaptureId { get; set; }
    public decimal? PayPalAmountUsd { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ShopOrderItem> Items { get; set; } = new();
}

public class ShopOrderItem
{
    public int ShopOrderItemId { get; set; }
    public int ShopOrderId { get; set; }
    public ShopOrder ShopOrder { get; set; } = null!;
    public int ShopProductId { get; set; }
    public ShopProduct ShopProduct { get; set; } = null!;
    [Required, StringLength(160)] public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPriceJod { get; set; }
    public int? CategoryId { get; set; }
    public int ManufacturerId { get; set; }
    [StringLength(80)] public string? ModelNumber { get; set; }
    public int? WarrantyMonths { get; set; }
}

public class ShopCartItem
{
    public int ShopCartItemId { get; set; }
    [Required] public string UserId { get; set; } = "";
    public int ShopProductId { get; set; }
    public ShopProduct ShopProduct { get; set; } = null!;
    public int Quantity { get; set; }
}
