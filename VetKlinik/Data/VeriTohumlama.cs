using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında veritabanına olması gereken başlangıç verilerini ekler.
public static class VeriTohumlama
{
    public const string AdminEposta = "b231210037@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    // Veritabanı yoksa oluşturur, uygulanmamış migration varsa uygular.
    // Böylece projeyi indiren kişi "dotnet ef database update" yazmadan çalıştırabilir.
    public static async Task VeritabaniniHazirlaAsync(IServiceProvider servisler)
    {
        using (var kapsam = servisler.CreateScope())
        {
            var context = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
            await context.Database.MigrateAsync();
        }
    }

    public static async Task RolleriVeAdminiOlusturAsync(IServiceProvider servisler)
    {
        // UserManager ve RoleManager her istek için ayrı oluşturulan servisler olduğundan
        // uygulama açılırken bunlara ulaşmak için geçici bir kapsam (scope) açıyoruz.
        using (var kapsam = servisler.CreateScope())
        {
            var rolYoneticisi = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();

            // 1) Rolleri oluştur (yoksa).
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                {
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2) Admin hesabını oluştur (yoksa) ve Admin rolüne ekle.
            var admin = await kullaniciYoneticisi.FindByEmailAsync(AdminEposta);
            if (admin == null)
            {
                admin = new Kullanici
                {
                    UserName = AdminEposta,
                    Email = AdminEposta,
                    AdSoyad = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };

                var sonuc = await kullaniciYoneticisi.CreateAsync(admin, AdminSifre);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(", ", sonuc.Errors.Select(h => h.Description));
                    throw new Exception("Admin hesabı oluşturulamadı: " + hatalar);
                }

                await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
            }
        }
    }

    // Klinik bilgisi tablosu boşsa varsayılan çalışma saatlerini ekler.
    // Admin daha sonra panelden değiştirebilir.
    public static async Task KlinikBilgisiniOlusturAsync(IServiceProvider servisler)
    {
        using (var kapsam = servisler.CreateScope())
        {
            var context = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();

            if (!context.KlinikBilgileri.Any())
            {
                context.KlinikBilgileri.Add(new KlinikBilgisi
                {
                    Ad = "VetKlinik Veteriner Kliniği",
                    AcilisSaati = new TimeOnly(9, 0),
                    KapanisSaati = new TimeOnly(18, 0)
                });
                await context.SaveChangesAsync();
            }
        }
    }
}
