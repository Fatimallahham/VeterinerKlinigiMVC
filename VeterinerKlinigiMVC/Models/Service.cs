using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigiMVC.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
        [Range(1, 480, ErrorMessage = "Hizmet süresi 1-480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (Dakika)")]
        public int Duration { get; set; }

        [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ücret (TL)")]
        public decimal Price { get; set; }

        [Display(Name = "Aktif Mi?")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Klinik")]
        public int? ClinicId { get; set; }

        [ValidateNever]
        public Clinic? Clinic { get; set; }

        [ValidateNever]
        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        [ValidateNever]
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}