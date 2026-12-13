namespace VetKlinik.Services;

// Randevu alınabilecek boş bir saat: hangi hekim, ne zaman başlıyor, ne zaman bitiyor.
public class UygunSaat
{
    public int VeterinerId { get; set; }
    public string VeterinerAdi { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
}
