
using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.ViewModels
{
    public class RegisterViewModel
    {
        [StringLength(100)] public string? BusinessRegistrationNumber { get; set; }
        [StringLength(100)] public string? BusinessLicenseNumber { get; set; }
        [StringLength(200)] public string? AuthorizedRepresentative { get; set; }
        [StringLength(100)] public string? RepresentativeJobTitle { get; set; }
        [StringLength(100)] public string? BusinessType { get; set; }
        [Required]
        public string FullName { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required]
        [Compare("Password")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";

        
    }
}
