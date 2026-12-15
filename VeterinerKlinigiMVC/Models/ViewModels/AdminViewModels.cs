using System.ComponentModel.DataAnnotations;
using VeterinerKlinigiMVC.Models.Dtos;

namespace VeterinerKlinigiMVC.Models.ViewModels
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinarianId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime Date { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Randevu saati zorunludur.")]
        [Display(Name = "Randevu Saati")]
        public string Time { get; set; } = "10:00";

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int TotalClinics { get; set; }
        public int TotalServices { get; set; }
        public int TotalVeterinarians { get; set; }
        public int TotalPets { get; set; }
        public int TotalUsers { get; set; }
        public int PendingAppointments { get; set; }
        public int ApprovedAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int UpcomingVaccinations { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<AppointmentDto> RecentAppointments { get; set; } = new();
    }

    public class UserRoleViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
        public int? LinkedVeterinarianId { get; set; }
        public string? LinkedVeterinarianName { get; set; }
    }

    public class McpSettingsViewModel
    {
        public string ApiToken { get; set; } = string.Empty;
        public string McpEndpointUrl { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public List<string> UserRoles { get; set; } = new();
    }
}

