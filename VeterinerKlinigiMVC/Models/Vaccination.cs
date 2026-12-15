using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigiMVC.Models
{
    public class Vaccination : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }

        [ValidateNever]
        public Pet Pet { get; set; } = null!;

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime DateAdministered { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Bir Sonraki Doz Tarihi")]
        public DateTime? NextDueDate { get; set; }

        [Display(Name = "Uygulayan Hekim")]
        public int? VeterinarianId { get; set; }

        [ValidateNever]
        public Veterinarian? Veterinarian { get; set; }

        [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DateAdministered == default)
            {
                yield return new ValidationResult(
                    "Geçerli bir uygulama tarihi giriniz.",
                    new[] { nameof(DateAdministered) });
            }

            if (NextDueDate.HasValue && NextDueDate.Value.Date < DateAdministered.Date)
            {
                yield return new ValidationResult(
                    "Bir sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.",
                    new[] { nameof(NextDueDate) });
            }
        }
    }
}

