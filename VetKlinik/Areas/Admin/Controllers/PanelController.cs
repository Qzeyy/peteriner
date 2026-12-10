using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin panelinin ana sayfası: sistemdeki kayıt sayılarını gösterir.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PanelController : Controller
{
    private readonly UygulamaDbContext _context;

    public PanelController(UygulamaDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Panel
    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.EvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevuSayisi = await _context.Randevular
            .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

        return View();
    }
}
