
using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.ViewModels
{
    public class TechnicianRegisterViewModel : RegisterViewModel
    {
        [Required]
        public string Specialty { get; set; } = "";

        [Required]
        public string ServiceArea { get; set; } = "";

        [Required]
        [Range(0, 60)]
        public int? YearsOfExperience { get; set; }
    }
}
