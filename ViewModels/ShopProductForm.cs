using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.ViewModels;

public class ShopProductForm
{
    public int Id { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    [StringLength(2000)] public string Description { get; set; } = "";
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [StringLength(3000)] public string Specifications { get; set; } = "";
    [Range(1, 120)] public int? WarrantyMonths { get; set; }
    [StringLength(80)] public string? ModelNumber { get; set; }
    [Range(0.01, 1000000)] public decimal Price { get; set; }
    [Range(0, 90)] public int DiscountPercent { get; set; }
    [Range(0, 1000000)] public int Stock { get; set; }
    [Range(1, int.MaxValue)] public int ManufacturerId { get; set; }
    public bool IsPublished { get; set; }
    public IFormFile? Image { get; set; }
    public List<IFormFile> GalleryImages { get; set; } = new();
}
