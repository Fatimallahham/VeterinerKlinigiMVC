using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using VeterinerKlinigiMVC.Authentication;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Mcp;
using VeterinerKlinigiMVC.ModelBinding;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantısı
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity ve kullanıcı rolleri
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// API ve MCP için Bearer Token / X-Api-Key kimlik doğrulaması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationDefaults.AuthenticationScheme,
        options => { });

// Hem Cookie hem API Key destekleyen yetkilendirme politikası
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(ApiKeyAuthenticationDefaults.CombinedPolicy, policy =>
    {
        policy.AddAuthenticationSchemes(
            IdentityConstants.ApplicationScheme,
            ApiKeyAuthenticationDefaults.AuthenticationScheme);
        policy.RequireAuthenticatedUser();
    });
});

// MCP Inspector / yerel istemciler için CORS desteği
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpCors", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Mcp-Session-Id");
    });
});

// Ortak iş kuralları servis katmanı (MVC, REST API ve MCP aynı servisleri kullanır)
builder.Services.AddScoped<IVeterinarianService, VeterinerKlinigiMVC.Services.VeterinarianService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();

// MVC ve API servisleri (hem nokta hem virgül ondalık desteği)
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());
});

// Türkçe dil ve kültür ayarları
var culture = new CultureInfo("tr-TR");

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(culture);
    options.SupportedCultures = new[] { culture };
    options.SupportedUICultures = new[] { culture };
});

var app = builder.Build();

// HTTP istek hattı
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Türkçe yerelleştirme
app.UseRequestLocalization();

app.UseHttpsRedirection();
app.UseRouting();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

// Yetkilendirilmiş MCP sunucu ucu (/mcp)
app.MapVetMcpServer();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedRolesAsync(scope.ServiceProvider);
    await DbInitializer.SeedAdminAsync(scope.ServiceProvider);
    await DbInitializer.SeedSampleDataAsync(scope.ServiceProvider);
}

app.Run();