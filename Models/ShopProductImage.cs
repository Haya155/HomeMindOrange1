using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Models;

public class ShopProductImage
{
    public int ShopProductImageId { get; set; }
    public int ShopProductId { get; set; }
    public ShopProduct ShopProduct { get; set; } = null!;
    [Required, StringLength(300)] public string ImagePath { get; set; } = "";
}
