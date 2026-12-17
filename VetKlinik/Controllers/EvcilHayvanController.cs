using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Evcil hayvan işlemleri. Üye sadece kendi hayvanlarını, Admin tüm hayvanları görebilir.
[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly UygulamaDbContext _context;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly AsiServisi _asiServisi;

    public EvcilHayvanController(UygulamaDbContext context, UserManager<Kullanici> kullaniciYoneticisi, AsiServisi asiServisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _asiServisi = asiServisi;
    }

    // GÜVENLİK: Giriş yapan kullanıcının görmeye yetkili olduğu hayvanlar.
    // Admin tüm hayvanları, diğer kullanıcılar sadece kendi hayvanlarını görür.
    // Bütün işlemler bu sorgu üzerinden yapıldığı için, adres çubuğunda id değiştirilse bile
    // başkasının hayvanı bulunamaz ve 404 döner.
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        var sorgu = _context.EvcilHayvanlar.AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
        }

        return sorgu;
    }

    // GET: /EvcilHayvan
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await ErisilebilirHayvanlar()
            .Include(e => e.Sahip)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    // GET: /EvcilHayvan/Details/5
    // Veteriner de kendi hastasının sayfasını görebilir ama değiştiremez.
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvan = await _asiServisi.ErisilebilirHayvanlar(User)
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null)
        {
            return NotFound();
        }

        // Muayene geçmişi: hayvanın tamamlanmış randevuları, en yenisi önce.
        ViewBag.MuayeneGecmisi = await _context.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == id && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return View(hayvan);
    }

    // GET: /EvcilHayvan/Create
    // Hayvan kaydını sadece hayvan sahipleri (Üye) yapar.
    [Authorize(Roles = "Uye")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /EvcilHayvan/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        // Sahip formdan değil, giriş yapan kullanıcıdan alınır.
        hayvan.SahipId = _kullaniciYoneticisi.GetUserId(User)!;

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /EvcilHayvan/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // POST: /EvcilHayvan/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan formdanGelen)
    {
        if (id != formdanGelen.Id)
        {
            return NotFound();
        }

        // Kaydı yine yetki kontrollü sorguyla al; başkasının hayvanıysa bulunamaz.
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(formdanGelen);
        }

        // Sadece formdaki alanlar güncellenir; sahip değişmez.
        hayvan.Ad = formdanGelen.Ad;
        hayvan.Tur = formdanGelen.Tur;
        hayvan.Irk = formdanGelen.Irk;
        hayvan.DogumTarihi = formdanGelen.DogumTarihi;
        hayvan.Kilo = formdanGelen.Kilo;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    // GET: /EvcilHayvan/Delete/5 (silme onay sayfası)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // POST: /EvcilHayvan/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        // Onaylanmış veya tamamlanmış randevusu olan hayvan silinemez;
        // yoksa muayene geçmişi ve klinik geliri de kaybolurdu.
        var randevusuVar = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id &&
            (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi));
        if (randevusuVar)
        {
            TempData["Hata"] = $"{hayvan.Ad} için onaylanmış veya tamamlanmış randevu olduğu için silinemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Aşı kayıtları ve kalan randevular da silinir (veritabanında Cascade kuralı var).
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
