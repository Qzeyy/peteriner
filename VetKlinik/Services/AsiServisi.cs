using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Aşı takvimiyle ilgili kurallar: hangi aşı gecikmiş, hangisi yaklaşıyor?
public class AsiServisi
{
    private readonly UygulamaDbContext _context;

    public AsiServisi(UygulamaDbContext context)
    {
        _context = context;
    }

    // GÜVENLİK: Kullanıcının aşı takvimini görebileceği hayvanlar.
    // Admin: hepsi, Veteriner: randevusu olan hastaları, Üye: kendi hayvanları.
    public IQueryable<EvcilHayvan> ErisilebilirHayvanlar(ClaimsPrincipal kullanici)
    {
        var sorgu = _context.EvcilHayvanlar.Include(e => e.AsiKayitlari).AsQueryable();

        if (kullanici.IsInRole("Admin"))
        {
            return sorgu;
        }

        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici.IsInRole("Veteriner"))
        {
            return sorgu.Where(e => e.Randevular.Any(r => r.Veteriner!.KullaniciId == kullaniciId));
        }

        return sorgu.Where(e => e.SahipId == kullaniciId);
    }

    // Aşının durumunu döner. hayvaninAsilari: aynı hayvanın bütün aşı kayıtları.
    public static string AsiDurumu(AsiKaydi asi, IEnumerable<AsiKaydi> hayvaninAsilari)
    {
        if (asi.SonrakiDozTarihi == null)
        {
            return "Tek doz";
        }

        // Aynı aşı daha sonra tekrar yapıldıysa bu kaydın sonraki dozu zaten tamamlanmıştır.
        var yenilendiMi = hayvaninAsilari.Any(a =>
            a.AsiAdi.ToLower() == asi.AsiAdi.ToLower() && a.YapildigiTarih > asi.YapildigiTarih);
        if (yenilendiMi)
        {
            return "Yenilendi";
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (asi.SonrakiDozTarihi < bugun)
        {
            return "Gecikmiş";
        }

        if (asi.SonrakiDozTarihi <= bugun.AddDays(30))
        {
            return "Yaklaşıyor";
        }

        return "Planlı";
    }

    // Yapılması gereken dozlar (gecikmiş olanlar dahil), tarihi en yakın olan önce.
    public static List<AsiKaydi> BekleyenDozlar(IEnumerable<AsiKaydi> hayvaninAsilari)
    {
        return hayvaninAsilari
            .Where(a => a.SonrakiDozTarihi != null)
            .Where(a => AsiDurumu(a, hayvaninAsilari) != "Yenilendi")
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();
    }

    // Hayvanın aşı geçmişini ve bekleyen dozlarını hazırlar. REST API ve MCP ortak kullanır.
    public static AsiTakvimiDto TakvimHazirla(EvcilHayvan hayvan)
    {
        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            YapilanAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => DtoyaCevir(a, hayvan))
                .ToList(),
            BekleyenDozlar = BekleyenDozlar(hayvan.AsiKayitlari)
                .Select(a => DtoyaCevir(a, hayvan))
                .ToList()
        };
    }

    private static AsiDto DtoyaCevir(AsiKaydi asi, EvcilHayvan hayvan)
    {
        return new AsiDto
        {
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Durum = AsiDurumu(asi, hayvan.AsiKayitlari)
        };
    }
}
