using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

// Uygulama Türkçe kültürle çalışsın: ondalık ayırıcı virgül (150,50), para birimi ₺, tarih gg.aa.yyyy.
// Böylece hangi bilgisayarda çalışırsa çalışsın sayılar aynı şekilde okunur ve gösterilir.
var turkce = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = turkce;
CultureInfo.DefaultThreadCurrentUICulture = turkce;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Hazır İngilizce doğrulama mesajlarının Türkçesi.
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı giriniz.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} alanı için geçerli değil.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(deger => "Bu alan zorunludur.");
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanı için girilen değer geçerli değil.");
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
});

// Veritabanı: bağlantı dizesi appsettings.json içindeki "DefaultConnection"dan okunur.
builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Kullanıcı sistemi (Identity): kullanıcılar ve roller UygulamaDbContext üzerinden veritabanında tutulur.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Aynı e-postayla ikinci kez kayıt olunamasın.
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<UygulamaDbContext>()
    .AddErrorDescriber<TurkceKimlikHatalari>()
    .AddDefaultTokenProviders();

// İş kuralları servisleri. MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanır.
// Scoped: her istek için bir tane oluşturulur (DbContext gibi).
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();

// Giriş yapmamış kullanıcı yetki isteyen bir sayfaya girerse Giris'e,
// giriş yapmış ama yetkisi olmayan kullanıcı ErisimEngellendi'ye yönlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});

// MCP istemcileri için token ile giriş. Token 1 saat geçerlidir.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme, options =>
    {
        options.BearerTokenExpiration = TimeSpan.FromHours(1);
    });

// MCP sunucusu: yapay zekâ asistanlarının kullanabileceği araçlar.
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters()   // araçlardaki [Authorize] kurallarını uygular
    .WithTools<KlinikAraclari>();

var app = builder.Build();

// Uygulama açılırken önce veritabanını hazırlar, sonra rolleri, admin hesabını
// ve klinik bilgisini oluşturur (zaten varsa dokunmaz).
await VeriTohumlama.VeritabaniniHazirlaAsync(app.Services);
await VeriTohumlama.RolleriVeAdminiOlusturAsync(app.Services);
await VeriTohumlama.KlinikBilgisiniOlusturAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// 404 gibi içeriği boş cevaplarda kullanıcıya Türkçe bir sayfa göster.
// REST API ve MCP JSON ile çalıştığı için onların cevaplarına dokunulmaz.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/mcp"),
    sayfalar => sayfalar.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

app.UseRouting();

// Önce "kimsin?" (Authentication), sonra "yetkin var mı?" (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP adresi: /mcp. Geçerli token'ı olmayan istekler 401 alır.
app.MapMcp("/mcp").RequireAuthorization(politika => politika
    .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
    .RequireAuthenticatedUser());

// Sunucu oturum tutmadığı için GET ile dinleme desteklenmez. MCP standardı bu durumda 405 bekler;
// 404 dönerse bazı istemciler (örneğin MCP Inspector) araçları listelemez.
app.MapGet("/mcp", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed));

// Admin paneli gibi Area'lar için rota: /Admin/Hizmet/Edit/5
// Varsayılan rotadan önce yazılmalı.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
