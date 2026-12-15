namespace VetKlinik.Dtos;

// Bir hayvanın aşı geçmişi ve bekleyen dozları.
public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public List<AsiDto> YapilanAsilar { get; set; } = new List<AsiDto>();
    public List<AsiDto> BekleyenDozlar { get; set; } = new List<AsiDto>();
}

public class AsiDto
{
    public string AsiAdi { get; set; } = string.Empty;
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Tek doz, Yenilendi, Gecikmiş, Yaklaşıyor veya Planlı
    public string Durum { get; set; } = string.Empty;
}
