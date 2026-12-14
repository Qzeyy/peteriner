namespace VetKlinik.Dtos;

// API'nin döndürdüğü boş saat bilgisi. Entity yerine sadece gerekli alanları içerir.
public class UygunSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdi { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
}
