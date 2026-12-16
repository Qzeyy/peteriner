namespace VetKlinik.Dtos;

// Bir hizmet ve onu veren hekimler (MCP aracı için).
public class HizmetBilgisiDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public List<HekimDto> Hekimler { get; set; } = new List<HekimDto>();
}

public class HekimDto
{
    public int VeterinerId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
}
