using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Yapay zekâ asistanlarının çağırabildiği MCP araçları.
// İş kuralları burada yazılmaz; MVC sayfaları ve REST API ile aynı servisler çağrılır.
// Description yazılarını asistan okur ve hangi aracı ne zaman kullanacağına bunlara bakarak karar verir.
// "kullanici" parametresini asistan göndermez, sistem token'dan doldurur.
[McpServerToolType]
public class KlinikAraclari
{
    private readonly UygulamaDbContext _context;
    private readonly RandevuServisi _randevuServisi;
    private readonly AsiServisi _asiServisi;

    public KlinikAraclari(UygulamaDbContext context, RandevuServisi randevuServisi, AsiServisi asiServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
    }

    [McpServerTool(Name = "hizmetler_ve_hekimler", ReadOnly = true)]
    [Description("Klinikteki hizmetleri süre ve ücretleriyle, her hizmeti veren hekimlerle birlikte listeler.")]
    public async Task<List<HizmetBilgisiDto>> HizmetlerVeHekimler()
    {
        return await _context.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetBilgisiDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                Hekimler = h.Veterinerler
                    .OrderBy(v => v.AdSoyad)
                    .Select(v => new HekimDto { VeterinerId = v.Id, AdSoyad = v.AdSoyad })
                    .ToList()
            })
            .ToListAsync();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet için verilen tarihteki boş randevu saatlerini ve hekimleri listeler. Liste boşsa o gün uygun saat yoktur.")]
    public async Task<List<UygunSaatDto>> UygunSaatler(
        [Description("Hizmetin Id'si (hizmetler_ve_hekimler aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-28")] DateOnly tarih)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            // McpException mesajı asistana hata olarak iletilir.
            throw new McpException("Hizmet bulunamadı.");
        }

        var uygunSaatler = await _randevuServisi.UygunSaatleriGetir(hizmetId, tarih);

        return uygunSaatler
            .OrderBy(s => s.Baslangic)
            .Select(s => new UygunSaatDto
            {
                VeterinerId = s.VeterinerId,
                VeterinerAdi = s.VeterinerAdi,
                Baslangic = s.Baslangic,
                Bitis = s.Bitis
            })
            .ToList();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Adı verilen evcil hayvanın yapılan aşılarını ve bekleyen (gecikmiş veya yaklaşan) dozlarını getirir.")]
    public async Task<List<AsiTakvimiDto>> AsiTakvimi(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        // Sadece kullanıcının yetkili olduğu hayvanlar içinde aranır.
        var hayvanlar = await _asiServisi.ErisilebilirHayvanlar(kullanici)
            .Where(e => e.Ad == hayvanAdi)
            .ToListAsync();

        if (hayvanlar.Count == 0)
        {
            throw new McpException($"{hayvanAdi} adında bir evcil hayvan bulunamadı.");
        }

        return hayvanlar.Select(h => AsiServisi.TakvimHazirla(h)).ToList();
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının görebildiği randevuları tarih sırasıyla listeler.")]
    public async Task<List<RandevuDto>> Randevularim(ClaimsPrincipal kullanici)
    {
        var randevular = await _randevuServisi.ErisilebilirRandevular(kullanici)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();

        return randevular.Select(r => RandevuDto.Olustur(r)).ToList();
    }

    // Yazma yapan araç. Sadece üyeler kullanabilir; diğer roller bu aracı listede de görmez.
    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Authorize(Roles = "Uye")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmetin Id'si")] int hizmetId,
        [Description("Veterinerin Id'si")] int veterinerId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-28 10:00")] string baslangic)
    {
        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicZamani))
        {
            throw new McpException("Başlangıç zamanı yyyy-MM-dd HH:mm biçiminde olmalıdır. Örnek: 2026-12-28 10:00");
        }

        var hayvanlar = await _asiServisi.ErisilebilirHayvanlar(kullanici)
            .Where(e => e.Ad == hayvanAdi)
            .ToListAsync();

        if (hayvanlar.Count == 0)
        {
            throw new McpException($"{hayvanAdi} adında bir evcil hayvanınız yok.");
        }

        if (hayvanlar.Count > 1)
        {
            throw new McpException($"{hayvanAdi} adında birden fazla hayvanınız var. Lütfen randevuyu web sitesinden alın.");
        }

        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sonuc = await _randevuServisi.RandevuOlustur(hayvanlar[0].Id, veterinerId, hizmetId, baslangicZamani, kullaniciId);

        if (!sonuc.Basarili)
        {
            // Çakışma bir sistem hatası değildir; asistan nedeni okuyup başka saat önerebilir.
            return $"Randevu oluşturulamadı: {sonuc.Mesaj}";
        }

        return sonuc.Mesaj;
    }
}
