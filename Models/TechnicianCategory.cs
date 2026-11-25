
namespace HomeMindOrange1.Models;

public class TechnicianCategory
{
    public int TechnicianId { get; set; }
    public Technician Technician { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
