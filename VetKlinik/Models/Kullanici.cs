using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).
// E-posta, şifre, telefon gibi alanlar IdentityUser sınıfından hazır gelir.
public class Kullanici : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Üye rolündeki kullanıcının evcil hayvanları.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
