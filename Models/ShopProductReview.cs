using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.Models;

public class ShopProductReview
{
    public int ShopProductReviewId { get; set; }
    public int ShopProductId { get; set; }
    public ShopProduct ShopProduct { get; set; } = null!;
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    [Range(1, 5)] public int Rating { get; set; }
    [MaxLength(1000)] public string Comment { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public record ShopRating(int Count, double Average);
