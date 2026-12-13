using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu oluşturma işleminin sonucu. Başarısızsa Mesaj, nedenini açıklar.
public class RandevuSonucu
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public Randevu? Randevu { get; set; }
}
