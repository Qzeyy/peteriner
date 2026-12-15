namespace VetKlinik.Dtos;

// API'nin döndürdüğü randevu bilgisi. İlişkili tablolardan sadece isimler alınır.
public class RandevuDto
{
    public int Id { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string VeterinerAdi { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }
}
