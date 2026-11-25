using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
namespace HomeMindOrange1.ViewModels;

public class DeviceFormViewModel
{
    public int DeviceId { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required] public int CategoryId { get; set; }
    [Required] public int ManufacturerId { get; set; }
    [StringLength(150)] public string? ModelNumber { get; set; }
    [StringLength(150)] public string? SerialNumber { get; set; }
    [Required, StringLength(100)] public string Location { get; set; } = "";
    [DataType(DataType.Date)] public DateTime? PurchaseDate { get; set; }
    [DataType(DataType.Date)] public DateTime? WarrantyEndDate { get; set; }
    [Range(0, 999999999)] public decimal? PurchasePrice { get; set; }
    [StringLength(150)] public string? WarrantyProvider { get; set; }
    [StringLength(40)] public string? MaintenanceInterval { get; set; }
    public DateTime? LastServiceDate { get; set; }
    [StringLength(40)] public string? ReminderLead { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public IFormFile? DeviceImage { get; set; }
    public IFormFile? PurchaseProof { get; set; }
    public bool RemoveImage { get; set; }
    public bool RemoveProof { get; set; }
    public string? ExistingImagePath { get; set; }
    public string? ExistingProofPath { get; set; }
}
