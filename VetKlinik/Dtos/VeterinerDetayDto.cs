namespace VetKlinik.Dtos;

// Tek veteriner istendiğinde dönen bilgiler: listedekilere ek olarak çalışma saatleri.
public class VeterinerDetayDto : VeterinerDto
{
    public List<CalismaSaatiDto> CalismaSaatleri { get; set; } = new List<CalismaSaatiDto>();
}

// Örnek: Pazartesi, 09:00, 12:00
public class CalismaSaatiDto
{
    public string Gun { get; set; } = string.Empty;
    public string Baslangic { get; set; } = string.Empty;
    public string Bitis { get; set; } = string.Empty;
}
