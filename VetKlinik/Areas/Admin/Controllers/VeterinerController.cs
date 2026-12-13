using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerController(UygulamaDbContext context, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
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
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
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

        var kullaniciId = veteriner.KullaniciId;

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        // Hekimin giriş hesabı varsa onu da sil; artık kullanılmayacak.
        if (kullaniciId != null)
        {
            var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
            if (kullanici != null)
            {
                await _kullaniciYoneticisi.DeleteAsync(kullanici);
            }
        }

        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Veteriner/HesapOlustur/5
    public async Task<IActionResult> HesapOlustur(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }

        // Her hekimin tek hesabı olur.
        if (veteriner.KullaniciId != null)
        {
            TempData["Hata"] = "Bu hekimin zaten bir giriş hesabı var.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ViewBag.VeterinerAdi = veteriner.AdSoyad;
        return View(new HekimHesapViewModel { VeterinerId = id });
    }

    // POST: /Admin/Veteriner/HesapOlustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HesapOlustur(HekimHesapViewModel model)
    {
        var veteriner = await _context.Veterinerler.FindAsync(model.VeterinerId);
        if (veteriner == null || veteriner.KullaniciId != null)
        {
            return NotFound();
        }

        if (ModelState.IsValid && await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta) != null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap var.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.VeterinerAdi = veteriner.AdSoyad;
            return View(model);
        }

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = veteriner.AdSoyad
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            ViewBag.VeterinerAdi = veteriner.AdSoyad;
            return View(model);
        }

        // Hesaba Veteriner rolünü ver ve hekim kaydına bağla.
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Veteriner");
        veteriner.KullaniciId = kullanici.Id;
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} için giriş hesabı oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // Formdaki onay kutuları için tüm hizmetleri ve işaretli olanları View'a gönderir.
    private async Task HizmetListesiniHazirla(List<int> seciliIdler)
    {
        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetIdleri = seciliIdler;
    }
}
