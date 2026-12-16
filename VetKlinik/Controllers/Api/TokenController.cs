using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// MCP istemcisi tarayıcı gibi çerez kullanamadığı için giriş bilgileriyle bir token alır
// ve her istekte "Authorization: Bearer <token>" başlığında gönderir.
[Route("api/hesap/token")]
[ApiController]
public class TokenController : ControllerBase
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public TokenController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    // POST: /api/hesap/token
    [HttpPost]
    public async Task<IActionResult> Post(TokenIstegiDto istek)
    {
        var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(istek.Eposta);

        // E-posta mı şifre mi yanlış belli edilmez.
        if (kullanici == null || !await _kullaniciYoneticisi.CheckPasswordAsync(kullanici, istek.Sifre))
        {
            return Unauthorized(new { mesaj = "E-posta veya şifre hatalı." });
        }

        // Kullanıcının kimliği: Id'si, adı ve rolleri. Token bu bilgileri şifreli olarak taşır.
        var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);

        // BearerScheme ile giriş yapınca cevap olarak token döner (çerez oluşmaz).
        return SignIn(kimlik, IdentityConstants.BearerScheme);
    }
}
