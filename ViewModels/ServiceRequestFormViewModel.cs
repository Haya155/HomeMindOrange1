using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.ViewModels;

public class ServiceRequestFormViewModel
{
    [Range(1, int.MaxValue)] public int DeviceId { get; set; }
    [Required] public string ServiceType { get; set; } = "Repair";
    [Required, StringLength(2000)] public string Problem { get; set; } = "";
    [Required, StringLength(250)] public string Location { get; set; } = "";
    [Range(-90d, 90d)] public double? Latitude { get; set; }
    [Range(-180d, 180d)] public double? Longitude { get; set; }
    [Required] public DateTime? PreferredDate { get; set; }
    [Required] public string PreferredTime { get; set; } = "";
    public int? RejectedRequestId { get; set; }
    public int? ConversationId { get; set; }
    public int? TechnicianId { get; set; }
    public int? ServiceCenterId { get; set; }
    public IFormFile? ServicePhoto { get; set; }
}
