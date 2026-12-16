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

            // Birden fazla uzman veteriner hekim, verdikleri hizmetler ve müsaitlik saatlerini ekle
            var existingVetCount = await context.Veterinarians.CountAsync();
            if (existingVetCount < 4)
            {
                var allServices = await context.Services.ToListAsync();

                var sampleVets = new[]
                {
                    new
                    {
                        FullName = "Ayşe Yılmaz",
                        Specialty = "Küçük Hayvan ve İç Hastalıkları",
                        Phone = "0532 101 20 30",
                        Email = "ayse.yilmaz@sakaryaveteriner.local",
                        ServiceKeywords = new[] { "Muayene", "Aşı", "Tıraş" },
                        Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
                        Start = new TimeSpan(9, 0, 0),
                        End = new TimeSpan(17, 0, 0)
                    },
                    new
                    {
                        FullName = "Mehmet Kaya",
                        Specialty = "Cerrahi ve Diş Hekimliği",
                        Phone = "0533 202 30 40",
                        Email = "mehmet.kaya@sakaryaveteriner.local",
                        ServiceKeywords = new[] { "Muayene", "Kısırlaştırma", "Diş" },
                        Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                        Start = new TimeSpan(9, 30, 0),
                        End = new TimeSpan(17, 30, 0)
                    },
                    new
                    {
                        FullName = "Zeynep Demir",
                        Specialty = "Dermatoloji ve Egzotik Hayvan",
                        Phone = "0534 303 40 50",
                        Email = "zeynep.demir@sakaryaveteriner.local",
                        ServiceKeywords = new[] { "Muayene", "Aşı", "Tıraş" },
                        Days = new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                        Start = new TimeSpan(10, 0, 0),
                        End = new TimeSpan(18, 0, 0)
                    },
                    new
                    {
                        FullName = "Emre Aydın",
                        Specialty = "Koruyucu Hekimlik ve Aşı Uzmanı",
                        Phone = "0535 404 50 60",
                        Email = "emre.aydin@sakaryaveteriner.local",
                        ServiceKeywords = new[] { "Aşı", "Muayene", "Diş" },
                        Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Saturday },
                        Start = new TimeSpan(9, 0, 0),
                        End = new TimeSpan(16, 30, 0)
                    }
                };

                foreach (var item in sampleVets)
                {
                    var alreadyExists = await context.Veterinarians
                        .AnyAsync(v => v.Email == item.Email || v.FullName == item.FullName);

                    if (alreadyExists)
                        continue;

                    var vet = new Veterinarian
                    {
                        FullName = item.FullName,
                        Specialty = item.Specialty,
                        Phone = item.Phone,
                        Email = item.Email,
                        IsActive = true,
                        ClinicId = defaultClinic.Id
                    };

                    context.Veterinarians.Add(vet);
                    await context.SaveChangesAsync();

                    // Hizmet eşleştirmeleri (en az 1 hizmet eşleşmezse tüm aktif hizmetlerden ilk 3'ünü bağla)
                    var matchedServices = allServices
                        .Where(s => s.IsActive && item.ServiceKeywords.Any(k => s.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    if (!matchedServices.Any())
                    {
                        matchedServices = allServices.Where(s => s.IsActive).Take(3).ToList();
                    }

                    foreach (var svc in matchedServices)
                    {
                        context.VeterinarianServices.Add(new VeterinarianService
                        {
                            VeterinarianId = vet.Id,
                            ServiceId = svc.Id
                        });
                    }

                    foreach (var day in item.Days)
                    {
                        context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                        {
                            VeterinarianId = vet.Id,
                            DayOfWeek = day,
                            StartTime = item.Start,
                            EndTime = item.End,
                            IsActive = true
                        });
                    }

                    await context.SaveChangesAsync();
                }
            }

            // Mevcut veterinerlerin hiç müsaitlik saati yoksa varsayılan hafta içi saatleri ekle
            var vetsWithoutSchedule = await context.Veterinarians
                .Include(v => v.Availabilities)
                .Where(v => !v.Availabilities.Any())
                .ToListAsync();

            foreach (var vet in vetsWithoutSchedule)
            {
                if (vet.ClinicId == null)
                    vet.ClinicId = defaultClinic.Id;

                var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
                foreach (var day in weekdays)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0),
                        IsActive = true
                    });
                }
            }

            if (vetsWithoutSchedule.Any())
            {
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