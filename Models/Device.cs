namespace HomeMindOrange1.Models
{
    public class Device
    {
        public int DeviceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ModelNumber { get; set; }
        public string? SerialNumber { get; set; }
        public string? Location { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public decimal? PurchasePrice { get; set; }
        public string? WarrantyProvider { get; set; }
        public string? MaintenanceInterval { get; set; }
        public DateTime? LastServiceDate { get; set; }
        public string? ReminderLead { get; set; }
        public string? Notes { get; set; }
        public string? ImagePath { get; set; }
        public string? PurchaseProofPath { get; set; }
        public int? ShopOrderItemId { get; set; }
        public int? ShopOrderUnit { get; set; }
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }
        public int? CompanyId { get; set; }
        public Company? Company { get; set; }
        public int? CompanyLocationId { get; set; }
        public CompanyLocation? CompanyLocation { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public int ManufacturerId { get; set; }
        public Manufacturer Manufacturer { get; set; } = null!;
        public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    }
}
