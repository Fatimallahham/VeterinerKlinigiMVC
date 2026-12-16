using VeterinerKlinigiMVC.Models.Dtos;

namespace VeterinerKlinigiMVC.Models.ViewModels
{
    public class HomeViewModel
    {
        public Clinic? PrimaryClinic { get; set; }
        public List<Clinic> Clinics { get; set; } = new();
        public List<ServiceSummaryDto> Services { get; set; } = new();
        public List<VeterinarianDto> Veterinarians { get; set; } = new();
        public int TotalPets { get; set; }
        public int TotalVeterinarians { get; set; }
        public int TotalServices { get; set; }
        public int TotalCompletedAppointments { get; set; }
    }
}
