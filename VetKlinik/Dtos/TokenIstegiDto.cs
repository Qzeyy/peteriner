using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// POST /api/hesap/token isteğinde gönderilen giriş bilgileri.
public class TokenIstegiDto
{
    [Required(ErrorMessage = "eposta zorunludur.")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "sifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}
