using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.Models;
public class BusinessVerificationDocument
{
    public int BusinessVerificationDocumentId { get; set; }
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? ServiceCenterId { get; set; }
    public ServiceCenter? ServiceCenter { get; set; }
    public int? ManufacturerId { get; set; }
    public Manufacturer? Manufacturer { get; set; }
    public ServiceCenterBrand? AuthorizedBrand { get; set; }
    public bool IsApproved { get; set; }
    [MaxLength(60)] public string Kind { get; set; } = "";
    [MaxLength(255)] public string FileName { get; set; } = "";
    [MaxLength(100)] public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
