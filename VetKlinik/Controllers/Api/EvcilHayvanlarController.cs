using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/evcilhayvanlar")]
[ApiController]
[Authorize]
public class EvcilHayvanlarController : ControllerBase
{
    private readonly AsiServisi _asiServisi;

    public EvcilHayvanlarController(AsiServisi asiServisi)
    {
        _asiServisi = asiServisi;
    }

    // GET: /api/evcilhayvanlar/5/asilar -> hayvanın aşı geçmişi ve bekleyen dozları
    [HttpGet("{id}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        // Başkasının hayvanıysa bulunamaz ve 404 döner.
        var hayvan = await _asiServisi.ErisilebilirHayvanlar(User).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
        }

        var sonuc = new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            YapilanAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => DtoyaCevir(a, hayvan))
                .ToList(),
            BekleyenDozlar = AsiServisi.BekleyenDozlar(hayvan.AsiKayitlari)
                .Select(a => DtoyaCevir(a, hayvan))
                .ToList()
        };

        return Ok(sonuc);
    }

    private static AsiDto DtoyaCevir(AsiKaydi asi, EvcilHayvan hayvan)
    {
        return new AsiDto
        {
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Durum = AsiServisi.AsiDurumu(asi, hayvan.AsiKayitlari)
        };
    }
}
