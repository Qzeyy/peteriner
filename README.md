# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B231210037
- **Ad Soyad:** Kuzey Yiğit
- **Ders Grubu:** 1-B
- **GitHub:** https://github.com/Qzeyy/peteriner

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

## İçindekiler

1. [Proje Hakkında](#1-proje-hakkında)
2. [Çalıştırma](#2-çalıştırma)
3. [Veritabanı Modeli](#3-veritabanı-modeli)
4. [Randevu Kuralları](#4-randevu-kuralları)
5. [Ekran Görüntüleri](#5-ekran-görüntüleri)
6. [REST API](#6-rest-api)
7. [MCP Sunucusu](#7-mcp-sunucusu)
8. [Klasör Yapısı](#8-klasör-yapısı)

## 1. Proje Hakkında

VetKlinik, tek bir veteriner kliniği için geliştirilmiş randevu ve hasta takip sistemidir.
Hayvan sahipleri evcil hayvanlarını ve aşılarını kaydeder, boş saatlerden birini seçerek randevu alır.
Veteriner randevuyu onaylar ya da reddeder, muayeneden sonra muayene notunu girer.
Admin klinik saatlerini, hizmetleri ve veterinerleri yönetir.

Aynı işlemler REST API ile ve bir yapay zekâ asistanından MCP araçlarıyla da yapılabilir.
İş kuralları `Services` klasöründe tek yerde yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanır.

### Roller

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Klinik saatleri, hizmetler, veterinerler ve çalışma saatlerini yönetir, veterinere giriş hesabı açar, bütün randevuları görür, onaylar veya reddeder, hizmet raporunu görür |
| **Veteriner** | Kendi randevularını onaylar veya reddeder, muayene notu girer, kendi hastalarının aşı ve muayene geçmişini görür |
| **Üye** | Siteye kayıt olur, evcil hayvanlarını ve aşı kayıtlarını yönetir, randevu alır, bekleyen randevusunu değiştirir veya iptal eder |

Bir üye, adres çubuğundaki id'yi değiştirse bile başka bir üyenin hayvanını veya randevusunu göremez.
Sorgular giriş yapan kullanıcıya göre filtrelenir, yetkisi olmayan kayıt için 404 döner.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- SQL Server LocalDB, Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

Formlar hem tarayıcıda (jQuery Validation) hem sunucuda (Data Annotations ve `IValidatableObject`) doğrulanır.

## 2. Çalıştırma

Gerekenler: .NET 10 SDK ve SQL Server LocalDB (Visual Studio ile birlikte gelir).

```
git clone https://github.com/Qzeyy/peteriner.git
cd peteriner
dotnet run --project VetKlinik
```

Uygulama http://localhost:5035 adresinde açılır. Veritabanı, roller, admin hesabı ve klinik bilgisi
ilk açılışta kendiliğinden oluşturulur, ayrıca komut çalıştırmak gerekmez.

| Hesap | E-posta | Şifre |
|---|---|---|
| Admin | b231210037@sakarya.edu.tr | sau |

İlk açılışta hizmet ve veteriner listesi boştur. Randevu alabilmek için sırasıyla:

1. Admin olarak giriş yapıp **Hizmetleri Yönet** sayfasından hizmet eklenir.
2. **Veterinerleri Yönet** sayfasından veteriner eklenir, verdiği hizmetler seçilir.
3. Veterinerin detay sayfasından çalışma saatleri eklenir ve giriş hesabı oluşturulur.
4. **Kayıt Ol** sayfasından üye olunur, evcil hayvan eklenir ve randevu alınır.

## 3. Veritabanı Modeli

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici |o--o| Veteriner : "giriş hesabı"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "bakar"
    Veteriner ||--o{ VeterinerMusaitlik : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "verir"
    Hizmet ||--o{ Randevu : "seçilir"

    Kullanici {
        string Id PK
        string AdSoyad
        string Email
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string KullaniciId FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        string Aciklama
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        datetime OlusturulmaZamani
    }
    KlinikBilgisi {
        int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
```

| Tablo | Açıklama |
|---|---|
| `Kullanici` | Identity kullanıcısı (`AspNetUsers` tablosu). Roller Identity'nin kendi tablolarında tutulur. |
| `EvcilHayvan` | Her hayvanın bir sahibi vardır, bir üyenin birden fazla hayvanı olabilir. |
| `AsiKaydi` | Aşının adı, yapıldığı tarih ve varsa sonraki doz tarihi. |
| `Veteriner` | Hekim bilgileri. Giriş hesabı isteğe bağlıdır, admin oluşturur. |
| `VeterinerMusaitlik` | Hekimin hangi gün hangi saatlerde çalıştığı. Öğle arası için aynı güne iki aralık girilebilir. |
| `Hizmet` | Süre ve ücret. Veteriner ile çoka çok ilişkilidir, ara tabloyu EF Core oluşturur. |
| `Randevu` | Süre ve ücret hizmetten kopyalanır. Hizmetin fiyatı sonradan değişse de eski randevu değişmez. |
| `KlinikBilgisi` | Kliniğin adı ve çalışma saatleri. Tek satırdır, diğer tablolarla ilişkisi yoktur. |

Randevusu olan bir hizmet veya veteriner silinemez. Evcil hayvan silinince aşı kayıtları ve bekleyen
randevuları da silinir, onaylanmış veya tamamlanmış randevusu olan hayvan ise silinemez.

## 4. Randevu Kuralları

Randevu durumları: **Bekliyor → Onaylandı → Tamamlandı** veya **Bekliyor → Reddedildi**

Randevu oluşturulurken `RandevuServisi` şunları kontrol eder, uygun değilse nedenini kullanıcıya yazar:

1. Geçmiş bir zaman ya da 1 yıldan ileri bir tarih seçilemez.
2. Hekim seçilen hizmeti veriyor olmalıdır.
3. Randevu, hizmet süresiyle birlikte klinik çalışma saatleri içinde kalmalıdır.
4. Hekim o gün ve o saatlerde çalışıyor olmalıdır.
5. Hekimin aynı zaman aralığında başka randevusu olmamalıdır.
6. Evcil hayvanın aynı zaman aralığında başka randevusu olmamalıdır.

İki randevu, biri diğeri bitmeden başlıyorsa çakışır:
`A.Başlangıç < B.Bitiş` ve `B.Başlangıç < A.Bitiş`. Reddedilen randevular saati doldurmaz.

## 5. Ekran Görüntüleri

**Ana sayfa**

![Ana sayfa](docs/screenshots/ana-sayfa.png)

**Randevu alma:** Hizmet ve tarih seçilince boş saatler REST API'den jQuery ile getirilir.

![Randevu alma](docs/screenshots/randevu-al.png)

**Üyenin randevuları**

![Randevularım](docs/screenshots/randevularim.png)

**Evcil hayvan sayfası:** Aşı kayıtları, durumları ve muayene geçmişi.

![Evcil hayvan](docs/screenshots/evcil-hayvan.png)

**Veterinerin onay ekranı**

![Onay ekranı](docs/screenshots/hekim-onay.png)

**Tamamlanan randevu ve muayene notu**

![Muayene notu](docs/screenshots/muayene-notu.png)

**Admin paneli:** Hizmet raporu `/api/raporlar/hizmetler` adresinden gelir.

![Admin paneli](docs/screenshots/admin-paneli.png)

**Veteriner yönetimi:** Verdiği hizmetler ve çalışma saatleri.

![Veteriner detayı](docs/screenshots/veteriner-detay.png)

## 6. REST API

API entity yerine DTO döndürür. Token ucu dışındaki bütün uçlar giriş ister, siteye giriş yapılınca oluşan cookie kullanılır.

| Metot | Adres | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| GET | `/api/veterinerler?hizmetId=3` | Veterinerler, istenirse hizmete göre filtreli | Giriş yapan herkes | 200 |
| GET | `/api/veterinerler/{id}` | Veterinerin detayı | Giriş yapan herkes | 200, 404 |
| GET | `/api/uygun-saatler?hizmetId=1&tarih=2026-12-28` | Seçilen gün ve hizmet için boş hekim ve saatler | Giriş yapan herkes | 200, 400, 404 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Aşı geçmişi ve bekleyen dozlar | Yetkili olduğu hayvan | 200, 404 |
| GET | `/api/randevular?durum=Bekliyor&tarih=2026-12-28` | Randevular, duruma ve tarihe göre filtreli | Kendi randevuları | 200 |
| GET | `/api/randevular/{id}` | Tek randevu | Kendi randevusu | 200, 404 |
| POST | `/api/randevular` | Randevu oluşturur | Üye | 201, 400 |
| GET | `/api/raporlar/hizmetler` | Hizmete göre randevu sayısı ve ciro | Admin | 200 |
| POST | `/api/hesap/token` | MCP istemcisi için token verir | Herkes | 200, 401 |

Giriş yapılmadan gelen istek **401**, rolü yetmeyen istek **403** alır.

### Örnek 1: Randevu oluşturma

İstek:

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangic": "2026-12-29T10:00:00"
}
```

Cevap: `201 Created`

```json
{
  "id": 6,
  "hayvanAdi": "Pamuk",
  "veterinerAdi": "Elif Demir",
  "hizmetAdi": "Muayene",
  "baslangic": "2026-12-29T10:00:00",
  "bitis": "2026-12-29T10:30:00",
  "sureDakika": 30,
  "ucret": 500.0,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

Aynı hekime 10:15 için ikinci bir randevu istenirse cevap: `400 Bad Request`

```json
{ "mesaj": "Elif Demir hekiminin 10:00-10:30 arasında başka bir randevusu var." }
```

### Örnek 2: Aşı geçmişi ve yaklaşan aşılar

`GET /api/evcilhayvanlar/1/asilar` → `200 OK` (kısaltılmıştır)

```json
{
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "yapilanAsilar": [
    { "asiAdi": "Karma", "yapildigiTarih": "2026-03-15", "sonrakiDozTarihi": "2027-03-15", "durum": "Planlı" }
  ],
  "bekleyenDozlar": [
    { "asiAdi": "İç Parazit", "yapildigiTarih": "2026-08-10", "sonrakiDozTarihi": "2026-11-10", "durum": "Gecikmiş" },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2025-12-27", "sonrakiDozTarihi": "2026-12-27", "durum": "Yaklaşıyor" }
  ]
}
```

Sonraki dozun tarihi geçmişse "Gecikmiş", 30 gün içindeyse "Yaklaşıyor", daha ilerideyse "Planlı" görünür.

## 7. MCP Sunucusu

MCP (Model Context Protocol), yapay zekâ asistanlarının bir uygulamanın işlevlerini araç olarak çağırmasını sağlar.
Örneğin kullanıcı asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda asistan `asi_takvimi` aracını çağırır
ve cevabı bu uygulamadan alır. Sunucunun adresi `/mcp`'dir.

| Araç | Parametreler | Ne yapar |
|---|---|---|
| `hizmetler_ve_hekimler` | – | Hizmetleri süre, ücret ve hekimleriyle listeler |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi` | `hayvanAdi` | Hayvanın aşı geçmişini ve bekleyen dozlarını döner |
| `randevularim` | – | Kullanıcının görebildiği randevuları listeler |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic` | **Veri yazar.** "Bekliyor" durumunda randevu oluşturur, saat uygun değilse nedenini açıklar. Sadece üyeler kullanabilir |

### Yetkilendirme

`/mcp` adresi token ister, token olmadan gelen istek 401 alır. Token 1 saat geçerlidir:

```http
POST /api/hesap/token
Content-Type: application/json

{ "eposta": "uye@ornek.com", "sifre": "..." }
```

Cevaptaki `accessToken` değeri her istekte `Authorization: Bearer <token>` başlığıyla gönderilir.
Araçlar kullanıcıyı bu token'dan tanır ve yalnızca o kullanıcının verisini döndürür.

### MCP Inspector ile deneme

```
npx @modelcontextprotocol/inspector
```

Açılan sayfada bağlantı türü **Streamable HTTP**, adres `http://localhost:5035/mcp` seçilir ve
`Authorization` başlığına `Bearer <token>` yazılır. Aşağıdaki görüntüler MCP Inspector'dan alınmıştır.

**`asi_takvimi`:** Pamuk'un aşıları

![asi_takvimi](docs/screenshots/mcp-asi-takvimi.png)

**`uygun_saatler`:** Seçilen gündeki boş saatler

![uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)

**`randevu_olustur`:** Saat doluysa nedeni açıklanır

![randevu_olustur çakışma](docs/screenshots/mcp-randevu-cakisma.png)

**`randevu_olustur`:** Uygun saatte randevu oluşur

![randevu_olustur](docs/screenshots/mcp-randevu-olustur.png)

## 8. Klasör Yapısı

```
VetKlinik/
├── Areas/Admin/       Admin paneli
├── Controllers/       MVC controller'ları
│   └── Api/           REST API controller'ları
├── Data/              DbContext, migration'lar ve başlangıç verileri
├── Dtos/              API ve MCP için veri transfer nesneleri
├── Mcp/               MCP araçları
├── Models/            Entity ve form sınıfları
├── Services/          İş kuralları (MVC, API ve MCP ortak kullanır)
├── Views/             Razor görünümleri
└── wwwroot/           Statik dosyalar (CSS, JS, kütüphaneler)
docs/screenshots/      Rapordaki ekran görüntüleri
```
