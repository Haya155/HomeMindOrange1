namespace HomeMindOrange1.Models;

public class ShopFavorite
{
    public int ShopFavoriteId { get; set; }
    public string UserId { get; set; } = "";
    public int ShopProductId { get; set; }
    public ShopProduct ShopProduct { get; set; } = null!;
}
