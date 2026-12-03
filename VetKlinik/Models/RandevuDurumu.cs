using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Randevunun hangi aşamada olduğunu gösterir.
// Randevu "Bekliyor" olarak oluşur; admin veya veteriner onaylar ya da reddeder.
public enum RandevuDurumu
{
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3
}
