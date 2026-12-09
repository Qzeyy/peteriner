using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Giriş, kayıt ve çıkış işlemleri.
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;   // kullanıcı oluşturma, rol ekleme
    private readonly SignInManager<Kullanici> _girisYoneticisi;     // giriş ve çıkış

    // Bu iki servis Program.cs'teki AddIdentity sayesinde otomatik olarak gelir (Dependency Injection).
    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    // GET: /Hesap/Giris
    // returnUrl: kullanıcı yetki isteyen bir sayfadan buraya yönlendirildiyse, girişten sonra oraya döner.
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST: /Hesap/Giris
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Kullanıcı adı olarak e-posta kullanıyoruz.
        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Sadece kendi sitemizin adreslerine yönlendir; başka bir siteye yönlendirme saldırısını önler.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // GET: /Hesap/Kayit
    public IActionResult Kayit()
    {
        return View();
    }

    // POST: /Hesap/Kayit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Aynı e-postayla ikinci bir hesap açılmasın.
        var mevcutKullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (mevcutKullanici != null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap var.");
            return View(model);
        }

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return View(model);
        }

        // Kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır.
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Uye");

        // Kayıttan sonra otomatik giriş yap.
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        return RedirectToAction("Index", "Home");
    }

    // POST: /Hesap/Cikis
    // Çıkış GET ile değil POST ile yapılır; böylece başka bir site gizli bir linkle kullanıcıyı çıkış yaptıramaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET: /Hesap/ErisimEngellendi
    // Giriş yapmış ama yetkisi olmayan kullanıcı (örneğin Üye, admin sayfasına girmeye çalışırsa) buraya gelir.
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
