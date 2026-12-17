using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Bir evcil hayvana yapılmış aşı ve bir sonraki doz tarihi.
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    // Tek dozluk aşılarda boş kalabilir.
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hatalar = new List<ValidationResult>();

        if (YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
        {
            hatalar.Add(new ValidationResult(
                "Aşının yapıldığı tarih bugünden sonra olamaz.",
                new[] { nameof(YapildigiTarih) }));
        }

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapildigiTarih)
        {
            hatalar.Add(new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) }));
        }

        return hatalar;
    }
}
