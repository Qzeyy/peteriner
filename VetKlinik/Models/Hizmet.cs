using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte sunulan hizmetler: muayene, aşı, kısırlaştırma, diş temizliği vb.
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    // Randevu çakışma kontrolünde bu süre kullanılacak.
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0.01, 100000, ErrorMessage = "Ücret 0'dan büyük olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Bu hizmeti verebilen veterinerler (çoka çok ilişki).
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
