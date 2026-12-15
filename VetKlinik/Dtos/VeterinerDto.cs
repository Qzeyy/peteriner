namespace VetKlinik.Dtos;

// Veteriner listesinde dönen bilgiler. Telefon ve hesap bilgisi bilerek eklenmedi.
public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<HizmetDto> Hizmetler { get; set; } = new List<HizmetDto>();
}
