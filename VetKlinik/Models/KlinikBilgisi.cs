using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Kliniğin adı ve çalışma saatleri. Tek klinik olduğu için tabloda tek satır bulunur.
// Randevular ve hekim çalışma saatleri bu aralığın dışına çıkamaz.
public class KlinikBilgisi : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hatalar = new List<ValidationResult>();

        if (KapanisSaati <= AcilisSaati)
        {
            hatalar.Add(new ValidationResult(
                "Kapanış saati, açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) }));
        }

        return hatalar;
    }
}
