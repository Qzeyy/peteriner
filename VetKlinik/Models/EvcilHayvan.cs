using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models;

// Hayvan sahibine ait evcil hayvan. Bir sahibin birden fazla hayvanı olabilir.
public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    // Örnek: Kedi, Köpek, Kuş
    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "Kilo 0 ile 500 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // Hayvanın sahibi (Kullanici tablosuna yabancı anahtar).
    // Formdan gelmez, sistem giriş yapan kullanıcıdan doldurur; bu yüzden form doğrulamasına girmez.
    [ValidateNever]
    public string SahipId { get; set; } = string.Empty;

    [ValidateNever]
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hatalar = new List<ValidationResult>();

        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            hatalar.Add(new ValidationResult(
                "Doğum tarihi bugünden sonra olamaz.",
                new[] { nameof(DogumTarihi) }));
        }

        if (DogumTarihi < DateOnly.FromDateTime(DateTime.Today).AddYears(-100))
        {
            hatalar.Add(new ValidationResult(
                "Doğum tarihi 100 yıldan eski olamaz.",
                new[] { nameof(DogumTarihi) }));
        }

        return hatalar;
    }
}
