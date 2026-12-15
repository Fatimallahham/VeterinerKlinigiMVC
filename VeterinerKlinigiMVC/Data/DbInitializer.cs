using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles = { "Admin", "Veteriner", "Üye" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    CheckResult(result);
                }
            }
        }

        public static async Task SeedAdminAsync(
            IServiceProvider serviceProvider)
        {
            var environment = serviceProvider
                .GetRequiredService<IWebHostEnvironment>();

            if (!environment.IsDevelopment())
                return;

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var email = configuration["AdminSettings:Email"];
            var password = configuration["AdminSettings:Password"];
            var fullName = configuration["AdminSettings:FullName"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(email);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName ?? "Sistem Yöneticisi",
                    EmailConfirmed = true
                };

                admin.PasswordHash = userManager.PasswordHasher
                    .HashPassword(admin, password);

                var result = await userManager.CreateAsync(admin);

                CheckResult(result);
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Admin e-posta adresi başka bir kullanıcıya ait.");
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                var result = await userManager.AddToRoleAsync(
                    admin, "Admin");

                CheckResult(result);
            }
        }

        public static async Task SeedSampleDataAsync(
            IServiceProvider serviceProvider)
        {
            var context = serviceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Varsayılan klinik tanımla (yoksa)
            Clinic defaultClinic;
            if (!await context.Clinics.AnyAsync())
            {
                defaultClinic = new Clinic
                {
                    Name = "Sakarya Merkez Veteriner Kliniği",
                    Address = "Serdivan, Sakarya",
                    Phone = "0264 000 00 00",
                    Email = "info@sakaryaveteriner.local",
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(18, 0, 0),
                    WorkingDays = "Pazartesi - Cumartesi",
                    Description = "Küçük hayvan, aşı, cerrahi ve bakım hizmetleri sunan merkez veteriner kliniği.",
                    IsActive = true
                };
                context.Clinics.Add(defaultClinic);
                await context.SaveChangesAsync();
            }
            else
            {
                defaultClinic = await context.Clinics.OrderBy(c => c.Id).FirstAsync();
            }

            // Temel hizmetler yoksa örnek hizmetleri ekle
            if (!await context.Services.AnyAsync())
            {
                var sampleServices = new List<Service>
                {
                    new() { Name = "Genel Muayene", Description = "Detaylı fiziksel kontrol ve sağlık değerlendirmesi.", Duration = 30, Price = 600, IsActive = true, ClinicId = defaultClinic.Id },
                    new() { Name = "Aşı Uygulaması", Description = "Kuduz, karma, lösemi ve parazit aşısı uygulamaları.", Duration = 20, Price = 450, IsActive = true, ClinicId = defaultClinic.Id },
                    new() { Name = "Kısırlaştırma", Description = "Ameliyat öncesi kontrol ve kısırlaştırma operasyonu.", Duration = 90, Price = 3500, IsActive = true, ClinicId = defaultClinic.Id },
                    new() { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği ve ağız bakımı.", Duration = 45, Price = 1500, IsActive = true, ClinicId = defaultClinic.Id },
                    new() { Name = "Tıraş ve Bakım", Description = "Tüy bakımı, tırnak kesimi ve hijyenik bakım.", Duration = 60, Price = 800, IsActive = true, ClinicId = defaultClinic.Id }
                };

                context.Services.AddRange(sampleServices);
                await context.SaveChangesAsync();
            }
        }

        private static void CheckResult(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }
        }
    }
}