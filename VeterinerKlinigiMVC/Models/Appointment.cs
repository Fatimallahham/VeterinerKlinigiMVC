using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigiMVC.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }

        [ValidateNever]
        public Pet Pet { get; set; } = null!;

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int ServiceId { get; set; }

        [ValidateNever]
        public Service Service { get; set; } = null!;

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinarianId { get; set; }

        [ValidateNever]
        public Veterinarian Veterinarian { get; set; } = null!;

        [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
        [Display(Name = "Randevu Tarihi ve Saati")]
        public DateTime AppointmentDate { get; set; }

        [Range(1, 480)]
        [Display(Name = "Süre (Dakika)")]
        public int DurationMinutes { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ücret (TL)")]
        public decimal Price { get; set; }

        [Display(Name = "Durum")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [StringLength(500, ErrorMessage = "Randevu notu en fazla 500 karakter olabilir.")]
        [Display(Name = "Randevu Notu")]
        public string? Notes { get; set; }

        [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string? ExaminationNote { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [NotMapped]
        public DateTime EndDate => AppointmentDate.AddMinutes(DurationMinutes);
    }
}

