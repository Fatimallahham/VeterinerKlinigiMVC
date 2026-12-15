
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigiMVC.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(128)]
        [Display(Name = "MCP API Anahtarı")]
        public string? McpApiKey { get; set; }

        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    }
}
