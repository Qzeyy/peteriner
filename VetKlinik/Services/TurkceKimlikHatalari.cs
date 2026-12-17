using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Services;

// Identity'nin (üyelik sistemi) hazır İngilizce hata mesajlarının Türkçesi.
// Sadece uygulamada karşılaşılabilecek mesajlar değiştirildi.
public class TurkceKimlikHatalari : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName)
    {
        return new IdentityError { Code = nameof(DuplicateUserName), Description = "Bu e-posta adresiyle zaten bir hesap var." };
    }

    public override IdentityError DuplicateEmail(string email)
    {
        return new IdentityError { Code = nameof(DuplicateEmail), Description = "Bu e-posta adresiyle zaten bir hesap var." };
    }

    // Kullanıcı adı olarak e-posta kullanıldığı için mesajda e-posta yazıyor.
    public override IdentityError InvalidUserName(string? userName)
    {
        return new IdentityError { Code = nameof(InvalidUserName), Description = "E-posta adresinde Türkçe karakter veya geçersiz işaret kullanılamaz." };
    }

    public override IdentityError InvalidEmail(string? email)
    {
        return new IdentityError { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi giriniz." };
    }

    public override IdentityError PasswordTooShort(int length)
    {
        return new IdentityError { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };
    }

    public override IdentityError DefaultError()
    {
        return new IdentityError { Code = nameof(DefaultError), Description = "Beklenmeyen bir hata oluştu." };
    }
}
