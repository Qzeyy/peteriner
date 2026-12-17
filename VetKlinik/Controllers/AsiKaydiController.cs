using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Aşı kayıtları. Aşılar hayvanın detay sayfasında listelenir;
// burada ekleme, düzenleme ve silme yapılır.
[Authorize]
public class AsiKaydiController : Controller
{
    private readonly UygulamaDbContext _context;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public AsiKaydiController(UygulamaDbContext context, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GÜVENLİK: Kullanıcının erişebildiği hayvanı getirir (Admin: hepsi, diğerleri: kendi hayvanı).
    // Başkasının hayvanıysa null döner.
    private async Task<EvcilHayvan?> ErisilebilirHayvaniGetir(int hayvanId)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == hayvanId);
        if (hayvan == null)
        {
            return null;
        }

        if (!User.IsInRole("Admin") && hayvan.SahipId != _kullaniciYoneticisi.GetUserId(User))
        {
            return null;
        }

        return hayvan;
    }

    // GÜVENLİK: Kullanıcının erişebildiği aşı kaydını, hayvanıyla birlikte getirir.
    private async Task<AsiKaydi?> ErisilebilirAsiyiGetir(int asiId)
    {
        var asi = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId);

        if (asi == null || asi.EvcilHayvan == null)
        {
            return null;
        }

        if (!User.IsInRole("Admin") && asi.EvcilHayvan.SahipId != _kullaniciYoneticisi.GetUserId(User))
        {
            return null;
        }

        return asi;
    }

    // Aşı, hayvan doğmadan önce yapılmış olamaz.
    // Hayvanın doğum tarihi gerektiği için bu kontrol modelde değil burada yapılır.
    private void DogumTarihiniKontrolEt(AsiKaydi asi, EvcilHayvan hayvan)
    {
        if (asi.YapildigiTarih < hayvan.DogumTarihi)
        {
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih),
                $"Aşı tarihi, {hayvan.Ad} isimli hayvanın doğum tarihinden ({hayvan.DogumTarihi:dd.MM.yyyy}) önce olamaz.");
        }
    }

    // GET: /AsiKaydi/Create?hayvanId=5
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await ErisilebilirHayvaniGetir(hayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        var asi = new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        };
        return View(asi);
    }

    // POST: /AsiKaydi/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        // Formdaki hayvan id'si değiştirilmiş olabilir; yine sahiplik kontrolü yapılır.
        var hayvan = await ErisilebilirHayvaniGetir(asi.EvcilHayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        DogumTarihiniKontrolEt(asi, hayvan);

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{asi.AsiAdi} aşısı eklendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvan.Id });
    }

    // GET: /AsiKaydi/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await ErisilebilirAsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    // POST: /AsiKaydi/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi formdanGelen)
    {
        if (id != formdanGelen.Id)
        {
            return NotFound();
        }

        var asi = await ErisilebilirAsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        DogumTarihiniKontrolEt(formdanGelen, asi.EvcilHayvan!);

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            formdanGelen.EvcilHayvanId = asi.EvcilHayvanId;
            return View(formdanGelen);
        }

        // Aşının hangi hayvana ait olduğu değiştirilemez; sadece aşı bilgileri güncellenir.
        asi.AsiAdi = formdanGelen.AsiAdi;
        asi.YapildigiTarih = formdanGelen.YapildigiTarih;
        asi.SonrakiDozTarihi = formdanGelen.SonrakiDozTarihi;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{asi.AsiAdi} aşısı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // GET: /AsiKaydi/Delete/5 (silme onay sayfası)
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await ErisilebilirAsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        return View(asi);
    }

    // POST: /AsiKaydi/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await ErisilebilirAsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        var hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{asi.AsiAdi} aşısı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
    }
}
