using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Models;

public class ShopProduct
{
    public int ShopProductId { get; set; }
    public int ServiceCenterId { get; set; }
    public ServiceCenter ServiceCenter { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public Manufacturer Manufacturer { get; set; } = null!;
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    [StringLength(3000)] public string Specifications { get; set; } = "";
    [Range(1, 120)] public int? WarrantyMonths { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    [StringLength(2000)] public string Description { get; set; } = "";
    [StringLength(80)] public string? ModelNumber { get; set; }
    [StringLength(300)] public string? ImagePath { get; set; }
    [Range(0.01, 1000000)] public decimal Price { get; set; }
    [Range(0, 90)] public int DiscountPercent { get; set; }
    [Range(0, 1000000)] public int Stock { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ShopProductImage> Gallery { get; set; } = new();
    public decimal CurrentPrice => Math.Round(Price * (100 - DiscountPercent) / 100m, 2, MidpointRounding.AwayFromZero);
}
