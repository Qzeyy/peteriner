# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** _(doldurulacak)_
- **Ad Soyad:** _(doldurulacak)_
- **Ders Grubu:** _(doldurulacak)_
- **GitHub:** _(doldurulacak)_

## Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

VetKlinik, ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.
Klinik hizmetleri, veteriner hekimler ve uzmanlık alanları, evcil hayvanların aşı ve muayene geçmişi
ile hayvan sahiplerinin randevuları bu sistem üzerinden yönetilir.

Uygulama ayrıca bir **REST API** ve yapay zekâ asistanlarının çağırabileceği bir
**MCP (Model Context Protocol) sunucusu** sunar.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (Admin / Veteriner / Üye rolleri)
- ModelContextProtocol.AspNetCore
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Klasör Yapısı

```
VetKlinik/
├── Areas/Admin/       Admin paneli
├── Controllers/       MVC controller'ları
│   └── Api/           REST API controller'ları
├── Data/              DbContext ve migration'lar
├── Dtos/              API ve MCP için veri transfer nesneleri
├── Mcp/               MCP sunucusu araçları
├── Models/            Entity sınıfları
├── Services/          İş kuralları (MVC, API ve MCP ortak kullanır)
├── Views/             Razor görünümleri
└── wwwroot/           Statik dosyalar (CSS, JS, kütüphaneler)
docs/screenshots/      README için ekran görüntüleri
```

## Rapor

_(Proje ilerledikçe ER diyagramı, ekran görüntüleri, API uçları ve MCP araçları eklenecek.)_
