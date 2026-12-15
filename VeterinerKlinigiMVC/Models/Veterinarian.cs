using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigiMVC.Models
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Veteriner adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
        [Display(Name = "Veteriner Adı")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Uzmanlık alanı en fazla 100 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string Specialty { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(30)]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Klinik")]
        public int? ClinicId { get; set; }

        [ValidateNever]
        public Clinic? Clinic { get; set; }

        [Display(Name = "Kullanıcı Hesabı")]
        public string? UserId { get; set; }

        [ValidateNever]
        public ApplicationUser? User { get; set; }

        [ValidateNever]
        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        [ValidateNever]
        public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

        [ValidateNever]
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}