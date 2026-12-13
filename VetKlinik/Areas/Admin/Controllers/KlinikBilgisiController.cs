using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Klinik adı ve çalışma saatlerinin düzenlendiği sayfa. Tek kayıt olduğu için sadece düzenleme var.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class KlinikBilgisiController : Controller
{
    private readonly UygulamaDbContext _context;

    public KlinikBilgisiController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/KlinikBilgisi
    public async Task<IActionResult> Index()
    {
        var klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    // POST: /Admin/KlinikBilgisi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind("Ad,AcilisSaati,KapanisSaati")] KlinikBilgisi formdanGelen)
    {
        if (!ModelState.IsValid)
        {
            return View(formdanGelen);
        }

        var klinik = await _context.KlinikBilgileri.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return NotFound();
        }

        klinik.Ad = formdanGelen.Ad;
        klinik.AcilisSaati = formdanGelen.AcilisSaati;
        klinik.KapanisSaati = formdanGelen.KapanisSaati;
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
