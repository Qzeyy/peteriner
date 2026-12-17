using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekimin haftanın belirli bir günündeki çalışma aralığı.
// Örnek: Pazartesi 09:00 - 17:00. Randevular yalnızca bu aralıklara alınabilir.
public class VeterinerMusaitlik : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }

    // Tek bir alana bakarak kontrol edilemeyen kural: bitiş, başlangıçtan sonra olmalı.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hatalar = new List<ValidationResult>();

        if (BitisSaati <= BaslangicSaati)
        {
            hatalar.Add(new ValidationResult(
                "Bitiş saati, başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) }));
        }

        return hatalar;
    }
}
