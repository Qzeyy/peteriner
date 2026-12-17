using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu ile ilgili iş kuralları. MVC sayfaları, REST API ve MCP araçları bu sınıfı kullanır;
// böylece kurallar tek yerde yazılmış olur.
public class RandevuServisi
{
    // Boş saatler 30 dakikada bir listelenir: 09:00, 09:30, 10:00 ...
    private const int SaatAraligiDakika = 30;

    private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

    private readonly UygulamaDbContext _context;

    // Randevu en fazla 1 yıl sonrasına alınabilir.
    public static DateOnly EnSonTarih()
    {
        return DateOnly.FromDateTime(DateTime.Today).AddYears(1);
    }

    public RandevuServisi(UygulamaDbContext context)
    {
        _context = context;
    }

    // Seçilen hizmeti verebilen hekimlerin, verilen gündeki boş saatlerini listeler.
    // haricRandevuId: randevu düzenlenirken kendi saati de boş görünsün diye verilir.
    public async Task<List<UygunSaat>> UygunSaatleriGetir(int hizmetId, DateOnly tarih, int? haricRandevuId = null)
    {
        var uygunSaatler = new List<UygunSaat>();

        if (tarih > EnSonTarih())
        {
            return uygunSaatler;
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        var klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
        if (hizmet == null || klinik == null)
        {
            return uygunSaatler;
        }

        // 1) Bu hizmeti verebilen hekimleri, çalışma saatleriyle birlikte al.
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // 2) O gündeki randevuları al (reddedilenler saati doldurmaz).
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var gununRandevulari = await _context.Randevular
            .Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi)
            .Where(r => r.Id != haricRandevuId)
            .ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            // 3) Hekimin bu haftanın gününe ait çalışma aralıkları (öğle arası varsa birden fazla olabilir).
            var gununAraliklari = veteriner.Musaitlikler
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);

            foreach (var aralik in gununAraliklari)
            {
                // 4) Hekimin saatleri ile klinik saatlerinin kesişimi.
                var baslangicSaati = aralik.BaslangicSaati > klinik.AcilisSaati ? aralik.BaslangicSaati : klinik.AcilisSaati;
                var bitisSaati = aralik.BitisSaati < klinik.KapanisSaati ? aralik.BitisSaati : klinik.KapanisSaati;

                var zaman = tarih.ToDateTime(baslangicSaati);
                var sonZaman = tarih.ToDateTime(bitisSaati);

                // 5) Hizmet süresi aralığa sığdığı sürece 30 dakikada bir ilerle.
                while (zaman.AddMinutes(hizmet.SureDakika) <= sonZaman)
                {
                    var bitis = zaman.AddMinutes(hizmet.SureDakika);

                    var doluMu = gununRandevulari.Any(r =>
                        r.VeterinerId == veteriner.Id &&
                        CakisiyorMu(r.BaslangicZamani, r.BitisZamani, zaman, bitis));

                    if (!doluMu && zaman > DateTime.Now)
                    {
                        uygunSaatler.Add(new UygunSaat
                        {
                            VeterinerId = veteriner.Id,
                            VeterinerAdi = veteriner.AdSoyad,
                            Baslangic = zaman,
                            Bitis = bitis
                        });
                    }

                    zaman = zaman.AddMinutes(SaatAraligiDakika);
                }
            }
        }

        return uygunSaatler;
    }

    // GÜVENLİK: Giriş yapan kullanıcının görebileceği randevular.
    // Admin: hepsi, Veteriner: kendi hastaları, Üye: kendi hayvanlarının randevuları.
    // MVC sayfaları ve REST API bu tek metodu kullanır.
    public IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal kullanici)
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (kullanici.IsInRole("Admin"))
        {
            return sorgu;
        }

        // Giriş yapan kullanıcının Id'si
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici.IsInRole("Veteriner"))
        {
            return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        }

        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    // Seçilen saat uygun değilse nedenini açıklayan bir metin, uygunsa null döner.
    // haricRandevuId: randevu düzenlenirken randevunun kendisiyle çakışması sayılmasın diye verilir.
    public async Task<string?> CakismaNedeni(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return "Seçilen hizmet bulunamadı.";
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
        {
            return "Seçilen veteriner bulunamadı.";
        }

        var klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return "Klinik çalışma saatleri tanımlanmamış.";
        }

        // Kural 1: Geçmişe randevu alınamaz.
        if (baslangic <= DateTime.Now)
        {
            return "Geçmiş bir zamana randevu alınamaz.";
        }

        if (DateOnly.FromDateTime(baslangic) > EnSonTarih())
        {
            return "En fazla 1 yıl sonrasına randevu alınabilir.";
        }

        // Kural 2: Hekim bu hizmeti verebiliyor olmalı.
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
        {
            return $"{veteriner.AdSoyad}, {hizmet.Ad} hizmetini vermiyor.";
        }

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var tarih = DateOnly.FromDateTime(baslangic);
        var gunAdi = Turkce.DateTimeFormat.GetDayName(baslangic.DayOfWeek);

        // Kural 3: Randevu, hizmet süresiyle birlikte klinik saatleri içinde kalmalı.
        if (baslangic < tarih.ToDateTime(klinik.AcilisSaati) || bitis > tarih.ToDateTime(klinik.KapanisSaati))
        {
            return $"Klinik {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} saatleri arasında açık. " +
                   $"Bu hizmet {hizmet.SureDakika} dakika sürüyor.";
        }

        // Kural 4: Hekim o gün ve o saatlerde çalışıyor olmalı.
        var gununAraliklari = veteriner.Musaitlikler
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToList();

        if (gununAraliklari.Count == 0)
        {
            return $"{veteriner.AdSoyad} {gunAdi} günü çalışmıyor.";
        }

        var calismaSaatindeMi = gununAraliklari.Any(m =>
            tarih.ToDateTime(m.BaslangicSaati) <= baslangic &&
            bitis <= tarih.ToDateTime(m.BitisSaati));

        if (!calismaSaatindeMi)
        {
            var saatler = string.Join(", ", gununAraliklari.Select(m => $"{m.BaslangicSaati:HH\\:mm}-{m.BitisSaati:HH\\:mm}"));
            return $"{veteriner.AdSoyad} {gunAdi} günü {saatler} saatleri arasında çalışıyor. " +
                   $"Randevu {hizmet.SureDakika} dakika sürdüğü için bu aralığa sığmıyor.";
        }

        // Kural 5: Hekimin aynı zaman aralığında başka randevusu olmamalı.
        var cakisanRandevu = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi)
            .Where(r => r.Id != haricRandevuId)
            .Where(r => r.BaslangicZamani < bitis && baslangic < r.BitisZamani)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();

        if (cakisanRandevu != null)
        {
            return $"{veteriner.AdSoyad} hekiminin {cakisanRandevu.BaslangicZamani:HH\\:mm}-{cakisanRandevu.BitisZamani:HH\\:mm} " +
                   "arasında başka bir randevusu var.";
        }

        // Kural 6: Aynı hayvanın o saatte başka bir hekimde randevusu olmamalı.
        var hayvaninRandevusuVar = await _context.Randevular
            .Where(r => r.EvcilHayvanId == evcilHayvanId)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi)
            .Where(r => r.Id != haricRandevuId)
            .AnyAsync(r => r.BaslangicZamani < bitis && baslangic < r.BitisZamani);

        if (hayvaninRandevusuVar)
        {
            return "Evcil hayvanınızın bu saatte başka bir randevusu var.";
        }

        return null;
    }

    // Randevuyu "Bekliyor" durumunda oluşturur. Uygun değilse nedenini döner.
    // kullaniciId: giriş yapan üye. Sadece kendi hayvanı için randevu alabilir.
    public async Task<RandevuSonucu> RandevuOlustur(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
        if (hayvan == null)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = "Evcil hayvan bulunamadı." };
        }

        var neden = await CakismaNedeni(evcilHayvanId, veterinerId, hizmetId, baslangic);
        if (neden != null)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = neden };
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(hizmet!.SureDakika),
            // Süre ve ücret hizmetten kopyalanır; hizmet sonradan değişse bile randevu değişmez.
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return new RandevuSonucu
        {
            Basarili = true,
            Mesaj = $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH\\:mm} randevusu oluşturuldu. Onay bekleniyor.",
            Randevu = randevu
        };
    }

    // Bekleyen bir randevunun hizmetini, hekimini veya saatini değiştirir.
    // Randevunun kullanıcıya ait olduğu controller'da kontrol edilmiş olmalıdır.
    public async Task<RandevuSonucu> RandevuGuncelle(Randevu randevu, int veterinerId, int hizmetId, DateTime baslangic)
    {
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = "Sadece bekleyen randevular değiştirilebilir." };
        }

        // Kendi eski saatiyle çakışması sayılmasın diye randevunun Id'si hariç tutulur.
        var neden = await CakismaNedeni(randevu.EvcilHayvanId, veterinerId, hizmetId, baslangic, randevu.Id);
        if (neden != null)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = neden };
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);

        randevu.VeterinerId = veterinerId;
        randevu.HizmetId = hizmetId;
        randevu.BaslangicZamani = baslangic;
        randevu.BitisZamani = baslangic.AddMinutes(hizmet!.SureDakika);
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        await _context.SaveChangesAsync();

        return new RandevuSonucu { Basarili = true, Mesaj = "Randevu güncellendi.", Randevu = randevu };
    }

    // Randevu durumları: Bekliyor -> Onaylandı -> Tamamlandı, ya da Bekliyor -> Reddedildi
    public async Task<RandevuSonucu> Onayla(Randevu randevu)
    {
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = "Sadece bekleyen randevular onaylanabilir." };
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _context.SaveChangesAsync();

        return new RandevuSonucu { Basarili = true, Mesaj = "Randevu onaylandı.", Randevu = randevu };
    }

    public async Task<RandevuSonucu> Reddet(Randevu randevu)
    {
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = "Sadece bekleyen randevular reddedilebilir." };
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        await _context.SaveChangesAsync();

        return new RandevuSonucu { Basarili = true, Mesaj = "Randevu reddedildi.", Randevu = randevu };
    }

    // Onaylanmış randevuyu tamamlar ve hekimin muayene notunu kaydeder.
    public async Task<RandevuSonucu> Tamamla(Randevu randevu, string? muayeneNotu)
    {
        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = "Sadece onaylanmış randevular tamamlanabilir." };
        }

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = muayeneNotu;
        await _context.SaveChangesAsync();

        return new RandevuSonucu { Basarili = true, Mesaj = "Randevu tamamlandı, muayene notu kaydedildi.", Randevu = randevu };
    }

    // İki zaman aralığı çakışıyor mu?
    // Biri diğeri bitmeden başlıyorsa çakışır: A.Başlangıç < B.Bitiş ve B.Başlangıç < A.Bitiş
    // Örnek: 10:00-10:30 ile 10:30-11:00 çakışmaz, 10:00-10:30 ile 10:15-10:45 çakışır.
    private static bool CakisiyorMu(DateTime aBaslangic, DateTime aBitis, DateTime bBaslangic, DateTime bBitis)
    {
        return aBaslangic < bBitis && bBaslangic < aBitis;
    }
}
