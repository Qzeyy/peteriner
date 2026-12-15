using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// Admin raporları. Admin panelindeki tablo bu adresi jQuery ile çağırır.
[Route("api/raporlar")]
[ApiController]
[Authorize(Roles = "Admin")]
public class RaporlarController : ControllerBase
{
    private readonly UygulamaDbContext _context;

    public RaporlarController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /api/raporlar/hizmetler -> hizmet türüne göre randevu sayısı ve gelir
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> Hizmetler()
    {
        // LINQ GroupBy, veritabanında SQL GROUP BY olarak çalışır.
        var rapor = await _context.Randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(grup => new HizmetRaporuDto
            {
                HizmetAdi = grup.Key,
                RandevuSayisi = grup.Count(),
                TamamlananSayisi = grup.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Gelire sadece tamamlanan randevular sayılır.
                Gelir = grup.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0)
            })
            .ToListAsync();

        return Ok(rapor.OrderByDescending(r => r.Gelir).ToList());
    }
}
