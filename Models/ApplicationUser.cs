using Microsoft.AspNetCore.Identity;

namespace HomeMindOrange1.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public string? ProfilePicturePath { get; set; }

        public string? City { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}