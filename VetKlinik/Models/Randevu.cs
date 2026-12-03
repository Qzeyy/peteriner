using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Bir evcil hayvan için, seçilen hekim ve hizmetle alınan randevu.
public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi. Çakışma kontrolü bu iki zamana bakarak yapılacak.
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Süre ve ücret randevu anında hizmetten kopyalanır.
    // Böylece hizmetin fiyatı sonradan değişse bile eski randevunun bilgisi değişmez.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Randevu tamamlandığında hekimin girdiği muayene notu.
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma Zamanı")]
    public DateTime OlusturulmaZamani { get; set; } = DateTime.Now;
}
