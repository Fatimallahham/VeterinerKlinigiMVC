using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigiMVC.Models
{
    public class Clinic : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
        [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
        [Display(Name = "Adres")]
        public string Address { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(30)]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan ClosingTime { get; set; } = new TimeSpan(18, 0, 0);

        [Required(ErrorMessage = "Çalışma günleri zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Çalışma Günleri")]
        public string WorkingDays { get; set; } = "Pazartesi - Cumartesi";

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Display(Name = "Aktif Mi?")]
        public bool IsActive { get; set; } = true;

        [ValidateNever]
        public ICollection<Service> Services { get; set; } = new List<Service>();

        [ValidateNever]
        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ClosingTime <= OpeningTime)
            {
                yield return new ValidationResult(
                    "Kapanış saati açılış saatinden sonra olmalıdır.",
                    new[] { nameof(ClosingTime) });
            }
        }
    }
}

