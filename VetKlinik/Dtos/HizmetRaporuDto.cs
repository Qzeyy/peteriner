namespace VetKlinik.Dtos;

// Bir hizmet türünün randevu sayısı ve geliri.
public class HizmetRaporuDto
{
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public int TamamlananSayisi { get; set; }

    // Sadece tamamlanan randevuların ücret toplamı
    public decimal Gelir { get; set; }
}
