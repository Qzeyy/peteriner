using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
[ApiController]
[Authorize]
public class VeterinerlerController : ControllerBase
{
    private readonly UygulamaDbContext _context;

    public VeterinerlerController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /api/veterinerler            -> bütün veterinerler
    // GET: /api/veterinerler?hizmetId=1 -> sadece bu hizmeti verenler
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Get(int? hizmetId)
    {
        var sorgu = _context.Veterinerler.AsQueryable();

        if (hizmetId != null)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        var veterinerler = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                Hizmetler = v.Hizmetler
                    .OrderBy(h => h.Ad)
                    .Select(h => new HizmetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                    .ToList()
            })
            .ToListAsync();

        return Ok(veterinerler);
    }

    // GET: /api/veterinerler/5
    [HttpGet("{id}")]
    public async Task<ActionResult<VeterinerDetayDto>> Get(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound(new { mesaj = "Veteriner bulunamadı." });
        }

        var gunAdlari = CultureInfo.CurrentCulture.DateTimeFormat;

        var sonuc = new VeterinerDetayDto
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            Hizmetler = veteriner.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                .ToList(),
            // Haftayı Pazartesi'den başlat: Pazar (0) en sona gelsin.
            CalismaSaatleri = veteriner.Musaitlikler
                .OrderBy(m => ((int)m.Gun + 6) % 7)
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => new CalismaSaatiDto
                {
                    Gun = gunAdlari.GetDayName(m.Gun),
                    Baslangic = m.BaslangicSaati.ToString("HH:mm"),
                    Bitis = m.BitisSaati.ToString("HH:mm")
                })
                .ToList()
        };

        return Ok(sonuc);
    }
}
