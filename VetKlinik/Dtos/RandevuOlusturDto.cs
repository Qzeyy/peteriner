using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// POST /api/randevular isteğinde gönderilecek bilgiler.
// Ücret, süre ve durum burada yok; bunları kullanıcı değil servis belirler.
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "evcilHayvanId zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "veterinerId zorunludur.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "hizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    // Örnek: 2026-12-21T10:00:00
    [Required(ErrorMessage = "baslangic zorunludur.")]
    public DateTime? Baslangic { get; set; }
}
