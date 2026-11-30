using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.ViewModels;

public class CompanyEquipmentForm
{
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Choose a company location.")] public int? CompanyLocationId { get; set; }
    [Required] public int? CategoryId { get; set; }
    [Required] public int? ManufacturerId { get; set; }
    [StringLength(150)] public string? ModelNumber { get; set; }
    [StringLength(150)] public string? SerialNumber { get; set; }
    [DataType(DataType.Date)] public DateTime? PurchaseDate { get; set; }
    [DataType(DataType.Date)] public DateTime? WarrantyEndDate { get; set; }
    [Range(0, 999999999)] public decimal? PurchasePrice { get; set; }
    [StringLength(40)] public string? MaintenanceInterval { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public int DeviceId { get; set; }
}
