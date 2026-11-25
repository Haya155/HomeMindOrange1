
namespace HomeMindOrange1.Models
{
    public class Manufacturer
    {
        public int ManufacturerId { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<Device> Devices { get; set; }= new List<Device>();
        public ICollection<ServiceCenterBrand> ServiceCenterBrands { get; set; } = new List<ServiceCenterBrand>();
    }
}
