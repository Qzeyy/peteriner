using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Randevu sayfaları. İş kuralları (çakışma, durum değişimi) RandevuServisi içindedir.
[Authorize]
public class RandevuController : Controller
{
    private readonly UygulamaDbContext _context;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly RandevuServisi _randevuServisi;

    public RandevuController(UygulamaDbContext context, UserManager<Kullanici> kullaniciYoneticisi, RandevuServisi randevuServisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
    }

    // GÜVENLİK: Giriş yapan kullanıcının görebileceği randevular.
    // Admin: hepsi, Veteriner: kendi hastaları, Üye: kendi hayvanlarının randevuları.
    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            return sorgu;
        }

        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (User.IsInRole("Veteriner"))
        {
            return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        }

        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    // GET: /Randevu?durum=Bekliyor
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var sorgu = ErisilebilirRandevular();

        if (durum != null)
        {
            sorgu = sorgu.Where(r => r.Durum == durum);
        }

        var randevular = await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();

        ViewBag.SeciliDurum = durum;
        return View(randevular);
    }

    // GET: /Randevu/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        return View(randevu);
    }

    // GET: /Randevu/Create
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        var hayvaniVar = await _context.EvcilHayvanlar.AnyAsync(e => e.SahipId == kullaniciId);
        if (!hayvaniVar)
        {
            TempData["Hata"] = "Randevu alabilmek için önce evcil hayvanınızı kaydedin.";
            return RedirectToAction("Create", "EvcilHayvan");
        }

        await FormListeleriniHazirla();
        return View(new RandevuFormViewModel { EvcilHayvanId = hayvanId });
    }

    // POST: /Randevu/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create(RandevuFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Kurallar serviste tekrar kontrol edilir; form verisi değiştirilmiş olsa bile çakışan randevu alınamaz.
            var sonuc = await _randevuServisi.RandevuOlustur(
                model.EvcilHayvanId!.Value,
                model.VeterinerId!.Value,
                model.HizmetId!.Value,
                model.Baslangic!.Value,
                _kullaniciYoneticisi.GetUserId(User)!);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await FormListeleriniHazirla();
        return View(model);
    }

    // GET: /Randevu/Edit/5
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular değiştirilebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await FormListeleriniHazirla();
        ViewBag.Randevu = randevu;
        return View(new RandevuFormViewModel
        {
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Baslangic = randevu.BaslangicZamani
        });
    }

    // POST: /Randevu/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id, RandevuFormViewModel model)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            // Randevunun hayvanı değiştirilemez; formdaki hayvan bilgisi kullanılmaz.
            var sonuc = await _randevuServisi.RandevuGuncelle(
                randevu, model.VeterinerId!.Value, model.HizmetId!.Value, model.Baslangic!.Value);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await FormListeleriniHazirla();
        ViewBag.Randevu = randevu;
        return View(model);
    }

    // GET: /Randevu/Delete/5 (üye için iptal, admin için silme onay sayfası)
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        return View(randevu);
    }

    // POST: /Randevu/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        // Üye sadece henüz onaylanmamış randevusunu iptal edebilir. Admin her randevuyu silebilir.
        if (!User.IsInRole("Admin") && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular iptal edilebilir. Lütfen klinikle iletişime geçin.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Randevu/Onayla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner,Admin")]
    public async Task<IActionResult> Onayla(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        var sonuc = await _randevuServisi.Onayla(randevu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Randevu/Reddet/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner,Admin")]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        var sonuc = await _randevuServisi.Reddet(randevu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Randevu/Tamamla/5 (muayene notu formu)
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Sadece onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(randevu);
    }

    // POST: /Randevu/Tamamla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> Tamamla(int id, string? muayeneNotu)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu) || muayeneNotu.Length > 2000)
        {
            ModelState.AddModelError("MuayeneNotu", "Muayene notu zorunludur ve en fazla 2000 karakter olabilir.");
            return View(randevu);
        }

        var sonuc = await _randevuServisi.Tamamla(randevu, muayeneNotu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Formdaki açılır listeler: üyenin hayvanları ve tüm hizmetler.
    private async Task FormListeleriniHazirla()
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        var hayvanlar = await _context.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");

        var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = hizmetler
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)"
            })
            .ToList();
    }
}
