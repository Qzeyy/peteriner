using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Klinik hizmetlerinin yönetimi (CRUD). Sadece Admin rolü erişebilir.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly UygulamaDbContext _context;

    public HizmetController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Hizmet
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    // GET: /Admin/Hizmet/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        // Bu hizmeti verebilen veterinerleri de getir.
        var hizmet = await _context.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // GET: /Admin/Hizmet/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Admin/Hizmet/Create
    // [Bind]: formdan sadece bu alanlar alınır; başka alan gönderilse bile dikkate alınmaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
    {
        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Hizmet/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // POST: /Admin/Hizmet/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
    {
        // Adresteki id ile formdaki id aynı olmalı.
        if (id != hizmet.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        var varMi = await _context.Hizmetler.AnyAsync(h => h.Id == id);
        if (!varMi)
        {
            return NotFound();
        }

        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Hizmet/Delete/5 (silme onay sayfası)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // POST: /Admin/Hizmet/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        // Randevusu olan hizmet silinemez (veritabanında Restrict kuralı var).
        var randevusuVar = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
        if (randevusuVar)
        {
            TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}
