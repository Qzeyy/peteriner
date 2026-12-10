using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Veteriner hekimlerin yönetimi (CRUD). Sadece Admin rolü erişebilir.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly UygulamaDbContext _context;

    public VeterinerController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Veteriner
    public async Task<IActionResult> Index()
    {
        // Include: her veterinerin hizmetlerini de aynı sorguda getirir.
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    // GET: /Admin/Veteriner/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // GET: /Admin/Veteriner/Create
    public async Task<IActionResult> Create()
    {
        await HizmetListesiniHazirla(new List<int>());
        return View();
    }

    // POST: /Admin/Veteriner/Create
    // secilenHizmetler: formdaki işaretli onay kutularının değerleri (hizmet Id'leri).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AdSoyad,UzmanlikAlani,Telefon")] Veteriner veteriner, List<int> secilenHizmetler)
    {
        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirla(secilenHizmetler);
            return View(veteriner);
        }

        // Seçilen hizmetleri veritabanından bulup veterinere bağla (çoka çok ilişki).
        veteriner.Hizmetler = await _context.Hizmetler
            .Where(h => secilenHizmetler.Contains(h.Id))
            .ToListAsync();

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Veteriner/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        var seciliIdler = veteriner.Hizmetler.Select(h => h.Id).ToList();
        await HizmetListesiniHazirla(seciliIdler);
        return View(veteriner);
    }

    // POST: /Admin/Veteriner/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,UzmanlikAlani,Telefon")] Veteriner formdanGelen, List<int> secilenHizmetler)
    {
        if (id != formdanGelen.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirla(secilenHizmetler);
            return View(formdanGelen);
        }

        // Kaydı mevcut hizmetleriyle birlikte veritabanından al, alanlarını güncelle.
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        veteriner.AdSoyad = formdanGelen.AdSoyad;
        veteriner.UzmanlikAlani = formdanGelen.UzmanlikAlani;
        veteriner.Telefon = formdanGelen.Telefon;

        // Hizmet listesini baştan kur: eskileri temizle, seçilenleri ekle.
        veteriner.Hizmetler.Clear();
        var yeniHizmetler = await _context.Hizmetler
            .Where(h => secilenHizmetler.Contains(h.Id))
            .ToListAsync();
        foreach (var hizmet in yeniHizmetler)
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Veteriner/Delete/5 (silme onay sayfası)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // POST: /Admin/Veteriner/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }

        // Randevusu olan veteriner silinemez (veritabanında Restrict kuralı var).
        var randevusuVar = await _context.Randevular.AnyAsync(r => r.VeterinerId == id);
        if (randevusuVar)
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} adına randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki onay kutuları için tüm hizmetleri ve işaretli olanları View'a gönderir.
    private async Task HizmetListesiniHazirla(List<int> seciliIdler)
    {
        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetIdleri = seciliIdler;
    }
}
