using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Hekimlerin haftalık çalışma saatleri. Saatler veterinerin detay sayfasında listelenir,
// burada ekleme ve silme yapılır.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class MusaitlikController : Controller
{
    private readonly UygulamaDbContext _context;

    public MusaitlikController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Musaitlik/Create?veterinerId=5
    public async Task<IActionResult> Create(int veterinerId)
    {
        var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
        if (veteriner == null)
        {
            return NotFound();
        }

        await FormBilgileriniHazirla(veteriner);

        var musaitlik = new VeterinerMusaitlik
        {
            VeterinerId = veterinerId,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeOnly(9, 0),
            BitisSaati = new TimeOnly(17, 0)
        };
        return View(musaitlik);
    }

    // POST: /Admin/Musaitlik/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        var veteriner = await _context.Veterinerler.FindAsync(musaitlik.VeterinerId);
        if (veteriner == null)
        {
            return NotFound();
        }

        // Kural 1: Çalışma saati klinik saatlerinin dışına çıkamaz.
        var klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
        if (klinik != null && (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati))
        {
            ModelState.AddModelError(string.Empty,
                $"Çalışma saatleri klinik saatleri ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}) içinde olmalıdır.");
        }

        // Kural 2: Aynı gün için çakışan iki çalışma aralığı olamaz.
        var cakisanVar = await _context.VeterinerMusaitlikler.AnyAsync(m =>
            m.VeterinerId == musaitlik.VeterinerId &&
            m.Gun == musaitlik.Gun &&
            m.BaslangicSaati < musaitlik.BitisSaati &&
            musaitlik.BaslangicSaati < m.BitisSaati);
        if (cakisanVar)
        {
            ModelState.AddModelError(string.Empty, "Bu gün için bu saatlerle çakışan bir çalışma aralığı zaten var.");
        }

        if (!ModelState.IsValid)
        {
            await FormBilgileriniHazirla(veteriner);
            return View(musaitlik);
        }

        _context.VeterinerMusaitlikler.Add(musaitlik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Çalışma saati eklendi.";
        return RedirectToAction("Details", "Veteriner", new { id = musaitlik.VeterinerId });
    }

    // POST: /Admin/Musaitlik/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var musaitlik = await _context.VeterinerMusaitlikler.FindAsync(id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        _context.VeterinerMusaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Çalışma saati silindi.";
        return RedirectToAction("Details", "Veteriner", new { id = musaitlik.VeterinerId });
    }

    private async Task FormBilgileriniHazirla(Veteriner veteriner)
    {
        ViewBag.VeterinerAdi = veteriner.AdSoyad;
        ViewBag.Klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
    }
}
