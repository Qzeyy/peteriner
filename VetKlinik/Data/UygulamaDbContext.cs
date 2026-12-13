using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Veritabanının koddaki karşılığı. Her DbSet, veritabanında bir tabloya karşılık gelir.
// IdentityDbContext'ten türediği için kullanıcı ve rol tabloları (AspNetUsers, AspNetRoles...) da burada oluşur.
public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options)
    {
    }

    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<KlinikBilgisi> KlinikBilgileri { get; set; }

    // Sınıflara bakarak anlaşılamayan ayarlar burada yapılır.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolarının ayarları için bu satır şart.
        base.OnModelCreating(modelBuilder);

        // Hayvanı olan bir kullanıcı silinemesin.
        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bir veteriner kaydına bağlı kullanıcı hesabı silinemesin.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        // Para alanları: toplam 10 basamak, virgülden sonra 2 basamak. Örnek: 12345678.90
        modelBuilder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);

        // Kilo: toplam 6 basamak, virgülden sonra 2 basamak. Örnek: 1234.56
        modelBuilder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);

        // Randevusu olan bir hizmet silinemesin; randevu geçmişi kaybolmasın.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevusu olan bir veteriner silinemesin.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Evcil hayvan silinirse randevuları da silinsin.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Evcil hayvan silinirse aşı kayıtları da silinsin.
        modelBuilder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
