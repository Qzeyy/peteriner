using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte çalışan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Örnek: "Küçük hayvan, Cerrahi"
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200, ErrorMessage = "Uzmanlık alanı en fazla 200 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Hekimin sisteme giriş yaptığı kullanıcı hesabı (isteğe bağlı).
    // Veteriner bu hesapla giriş yapıp kendi randevularını onaylar.
    [Display(Name = "Kullanıcı Hesabı")]
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Hekimin verebildiği hizmetler (çoka çok ilişki).
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Hekimin haftalık çalışma saatleri.
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
