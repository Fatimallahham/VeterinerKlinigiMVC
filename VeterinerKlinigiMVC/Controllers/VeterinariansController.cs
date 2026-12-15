using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinariansController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Veterinarians
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var veterinarians = await _context.Veterinarians
                .Include(v => v.Clinic)
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            return View(veterinarians);
        }

        // GET: Veterinarians/Details/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian = await _context.Veterinarians
                .Include(v => v.Clinic)
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (veterinarian == null)
                return NotFound();

            return View(veterinarian);
        }

        // GET: Veterinarians/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();
            return View(new Veterinarian { IsActive = true });
        }

        // POST: Veterinarians/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("FullName,Specialty,Phone,Email,IsActive,ClinicId,UserId")] Veterinarian veterinarian,
            List<int>? serviceIds)
        {
            if (ModelState.IsValid)
            {
                _context.Veterinarians.Add(veterinarian);
                await _context.SaveChangesAsync();

                if (serviceIds != null && serviceIds.Any())
                {
                    foreach (var sid in serviceIds.Distinct())
                    {
                        _context.VeterinarianServices.Add(new VeterinarianService
                        {
                            VeterinarianId = veterinarian.Id,
                            ServiceId = sid
                        });
                    }
                    await _context.SaveChangesAsync();
                }

                // Kullanıcı hesabı bağlandıysa Veteriner rolünü de ata
                if (!string.IsNullOrWhiteSpace(veterinarian.UserId))
                {
                    var linkedUser = await _userManager.FindByIdAsync(veterinarian.UserId);
                    if (linkedUser != null && !await _userManager.IsInRoleAsync(linkedUser, "Veteriner"))
                    {
                        await _userManager.AddToRoleAsync(linkedUser, "Veteriner");
                    }
                }

                TempData["SuccessMessage"] = $"Dr. {veterinarian.FullName} sisteme eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
                return RedirectToAction(nameof(ManageAvailability), new { id = veterinarian.Id });
            }

            await LoadDropdownsAsync(veterinarian.ClinicId, veterinarian.UserId, serviceIds);
            return View(veterinarian);
        }

        // GET: Veterinarians/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
                return NotFound();

            var selectedServices = veterinarian.VeterinarianServices.Select(vs => vs.ServiceId).ToList();
            await LoadDropdownsAsync(veterinarian.ClinicId, veterinarian.UserId, selectedServices);
            return View(veterinarian);
        }

        // POST: Veterinarians/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,FullName,Specialty,Phone,Email,IsActive,ClinicId,UserId")] Veterinarian veterinarian,
            List<int>? serviceIds)
        {
            if (id != veterinarian.Id)
                return NotFound();

            var existing = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (existing == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existing.FullName = veterinarian.FullName;
                existing.Specialty = veterinarian.Specialty;
                existing.Phone = veterinarian.Phone;
                existing.Email = veterinarian.Email;
                existing.IsActive = veterinarian.IsActive;
                existing.ClinicId = veterinarian.ClinicId;
                existing.UserId = veterinarian.UserId;

                // Çoktan çoğa hizmet ilişkilerini güncelle
                _context.VeterinarianServices.RemoveRange(existing.VeterinarianServices);
                if (serviceIds != null && serviceIds.Any())
                {
                    foreach (var sid in serviceIds.Distinct())
                    {
                        _context.VeterinarianServices.Add(new VeterinarianService
                        {
                            VeterinarianId = existing.Id,
                            ServiceId = sid
                        });
                    }
                }

                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(existing.UserId))
                {
                    var linkedUser = await _userManager.FindByIdAsync(existing.UserId);
                    if (linkedUser != null && !await _userManager.IsInRoleAsync(linkedUser, "Veteriner"))
                    {
                        await _userManager.AddToRoleAsync(linkedUser, "Veteriner");
                    }
                }

                TempData["SuccessMessage"] = $"Dr. {existing.FullName} bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(veterinarian.ClinicId, veterinarian.UserId, serviceIds);
            return View(veterinarian);
        }

        // GET: Veterinarians/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian = await _context.Veterinarians
                .Include(v => v.Clinic)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (veterinarian == null)
                return NotFound();

            return View(veterinarian);
        }

        // POST: Veterinarians/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veterinarian = await _context.Veterinarians
                .Include(v => v.Appointments)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
                return NotFound();

            if (veterinarian.Appointments.Any())
            {
                TempData["ErrorMessage"] = "Bu veteriner hekime ait randevular bulunduğu için silinemez. Pasif duruma alabilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinarians.Remove(veterinarian);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Veteriner hekim kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Veterinarians/ManageAvailability/5 (Admin veya ilgili Veteriner)
        public async Task<IActionResult> ManageAvailability(int? id)
        {
            var userId = _userManager.GetUserId(User);
            Veterinarian? vet;

            if (id == null && User.IsInRole("Veteriner"))
            {
                vet = await _context.Veterinarians
                    .Include(v => v.Availabilities)
                    .FirstOrDefaultAsync(v => v.UserId == userId);
            }
            else if (id != null)
            {
                vet = await _context.Veterinarians
                    .Include(v => v.Availabilities)
                    .FirstOrDefaultAsync(v => v.Id == id);
            }
            else
            {
                return NotFound();
            }

            if (vet == null)
                return NotFound();

            if (!User.IsInRole("Admin") && vet.UserId != userId)
                return Forbid();

            ViewBag.Veterinarian = vet;
            var list = vet.Availabilities
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList();

            return View(list);
        }

        // POST: Veterinarians/AddAvailability
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAvailability(
            int veterinarianId,
            DayOfWeek dayOfWeek,
            TimeSpan startTime,
            TimeSpan endTime)
        {
            var vet = await _context.Veterinarians.FindAsync(veterinarianId);
            if (vet == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && vet.UserId != userId)
                return Forbid();

            if (endTime <= startTime)
            {
                TempData["ErrorMessage"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(ManageAvailability), new { id = veterinarianId });
            }

            var overlaps = await _context.VeterinarianAvailabilities.AnyAsync(a =>
                a.VeterinarianId == veterinarianId &&
                a.DayOfWeek == dayOfWeek &&
                a.IsActive &&
                a.StartTime < endTime &&
                startTime < a.EndTime);

            if (overlaps)
            {
                TempData["ErrorMessage"] = "Bu gün için seçilen saat aralığı mevcut bir müsaitlik kaydıyla çakışıyor.";
                return RedirectToAction(nameof(ManageAvailability), new { id = veterinarianId });
            }

            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = veterinarianId,
                DayOfWeek = dayOfWeek,
                StartTime = startTime,
                EndTime = endTime,
                IsActive = true
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"{dayOfWeek.ToTurkishDayName()} ({startTime:hh\\:mm} - {endTime:hh\\:mm}) müsaitlik aralığı eklendi.";
            return RedirectToAction(nameof(ManageAvailability), new { id = veterinarianId });
        }

        // POST: Veterinarians/DeleteAvailability
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAvailability(int availabilityId)
        {
            var availability = await _context.VeterinarianAvailabilities
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == availabilityId);

            if (availability == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && availability.Veterinarian.UserId != userId)
                return Forbid();

            var vetId = availability.VeterinarianId;
            _context.VeterinarianAvailabilities.Remove(availability);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Müsaitlik kaydı silindi.";
            return RedirectToAction(nameof(ManageAvailability), new { id = vetId });
        }

        private async Task LoadDropdownsAsync(
            int? selectedClinicId = null,
            string? selectedUserId = null,
            List<int>? selectedServiceIds = null)
        {
            var services = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.Services = services.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.Duration} dk - {s.Price:N2} TL)",
                Selected = selectedServiceIds != null && selectedServiceIds.Contains(s.Id)
            }).ToList();

            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);

            var users = await _userManager.Users
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.Id,
                    Display = string.IsNullOrWhiteSpace(u.FullName) ? u.Email : $"{u.FullName} ({u.Email})"
                })
                .ToListAsync();

            ViewBag.Users = new SelectList(users, "Id", "Display", selectedUserId);
        }
    }
}
