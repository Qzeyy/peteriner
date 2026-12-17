using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly UygulamaDbContext _context;

    public HomeController(UygulamaDbContext context)
    {
        _context = context;
    }

    // Klinik adı ve çalışma saatleri admin panelinden değiştirildiği için veritabanından okunur.
    // Kayıt, uygulama açılırken oluşturulduğu için her zaman vardır.
    public async Task<IActionResult> Index()
    {
        var klinik = await _context.KlinikBilgileri.FirstAsync();
        return View(klinik);
    }

    public async Task<IActionResult> Hakkimizda()
    {
        var klinik = await _context.KlinikBilgileri.FirstAsync();
        return View(klinik);
    }

    // Bulunamayan sayfa veya kayıtlarda (404) boş ekran yerine bu sayfa gösterilir (bkz. Program.cs).
    public IActionResult Durum(int kod)
    {
        return View(kod);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
