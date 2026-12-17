using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Boş randevu saatlerini JSON olarak döndürür. Randevu formu bu adresi jQuery ile çağırır.
// GET: /api/uygun-saatler?hizmetId=1&tarih=2026-12-21
[Route("api/uygun-saatler")]
[ApiController]
[Authorize]
public class UygunSaatlerController : ControllerBase
{
    private readonly UygulamaDbContext _context;
    private readonly RandevuServisi _randevuServisi;

    public UygunSaatlerController(UygulamaDbContext context, RandevuServisi randevuServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
    }

    [HttpGet]
    public async Task<ActionResult<List<UygunSaatDto>>> Get(int hizmetId, DateOnly tarih, int? haricRandevuId = null)
    {
        // Tarih gönderilmemişse 400 (hatalı istek).
        if (tarih == default)
        {
            return BadRequest(new { mesaj = "Tarih gereklidir. Örnek: tarih=2026-12-21" });
        }

        if (tarih > RandevuServisi.EnSonTarih())
        {
            return BadRequest(new { mesaj = "En fazla 1 yıl sonrasına randevu alınabilir." });
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return NotFound(new { mesaj = "Hizmet bulunamadı." });
        }

        var uygunSaatler = await _randevuServisi.UygunSaatleriGetir(hizmetId, tarih, haricRandevuId);

        // Servisin sonucunu DTO'ya çevir (LINQ Select).
        var sonuc = uygunSaatler
            .OrderBy(s => s.Baslangic)
            .ThenBy(s => s.VeterinerAdi)
            .Select(s => new UygunSaatDto
            {
                VeterinerId = s.VeterinerId,
                VeterinerAdi = s.VeterinerAdi,
                Baslangic = s.Baslangic,
                Bitis = s.Bitis
            })
            .ToList();

        return Ok(sonuc);
    }
}
