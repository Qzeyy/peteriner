using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Randevu API'si. Yetki ve çakışma kuralları MVC sayfalarıyla aynı servisten gelir.
[Route("api/randevular")]
[ApiController]
[Authorize]
public class RandevularController : ControllerBase
{
    private readonly RandevuServisi _randevuServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public RandevularController(RandevuServisi randevuServisi, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _randevuServisi = randevuServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: /api/randevular?durum=Bekliyor&tarih=2026-12-21 (filtreler isteğe bağlı)
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Get(RandevuDurumu? durum, DateOnly? tarih)
    {
        var sorgu = _randevuServisi.ErisilebilirRandevular(User);

        if (durum != null)
        {
            sorgu = sorgu.Where(r => r.Durum == durum);
        }

        if (tarih != null)
        {
            // O günün başından ertesi günün başına kadar
            var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
            var ertesiGun = gunBasi.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < ertesiGun);
        }

        var randevular = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();

        return Ok(randevular.Select(r => DtoyaCevir(r)).ToList());
    }

    // GET: /api/randevular/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RandevuDto>> Get(int id)
    {
        var randevu = await _randevuServisi.ErisilebilirRandevular(User).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        }

        return Ok(DtoyaCevir(randevu));
    }

    // POST: /api/randevular
    // Eksik bilgi varsa [ApiController] otomatik olarak 400 döner.
    [HttpPost]
    [Authorize(Roles = "Uye")]
    public async Task<ActionResult<RandevuDto>> Post(RandevuOlusturDto istek)
    {
        var sonuc = await _randevuServisi.RandevuOlustur(
            istek.EvcilHayvanId!.Value,
            istek.VeterinerId!.Value,
            istek.HizmetId!.Value,
            istek.Baslangic!.Value,
            _kullaniciYoneticisi.GetUserId(User)!);

        if (!sonuc.Basarili)
        {
            // Çakışma veya başka bir kural: 400 ve nedeni
            return BadRequest(new { mesaj = sonuc.Mesaj });
        }

        // Hayvan, hekim ve hizmet adlarıyla birlikte tekrar oku.
        var randevu = await _randevuServisi.ErisilebilirRandevular(User).FirstAsync(r => r.Id == sonuc.Randevu!.Id);

        // 201 Created: cevabın Location başlığında yeni randevunun adresi bulunur.
        return CreatedAtAction(nameof(Get), new { id = randevu.Id }, DtoyaCevir(randevu));
    }

    private static RandevuDto DtoyaCevir(Randevu randevu)
    {
        return new RandevuDto
        {
            Id = randevu.Id,
            HayvanAdi = randevu.EvcilHayvan!.Ad,
            VeterinerAdi = randevu.Veteriner!.AdSoyad,
            HizmetAdi = randevu.Hizmet!.Ad,
            Baslangic = randevu.BaslangicZamani,
            Bitis = randevu.BitisZamani,
            SureDakika = randevu.SureDakika,
            Ucret = randevu.Ucret,
            Durum = randevu.Durum.ToString(),
            MuayeneNotu = randevu.MuayeneNotu
        };
    }
}
