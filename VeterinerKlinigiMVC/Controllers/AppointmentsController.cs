using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Models.ViewModels;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IAppointmentService appointmentService)
        {
            _context = context;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVeterinarian => User.IsInRole("Veteriner");

        // GET: Appointments
        public async Task<IActionResult> Index(AppointmentStatus? status = null, int? veterinarianId = null)
        {
            var userId = _userManager.GetUserId(User)!;
            var appointments = await _appointmentService.GetAppointmentsForUserAsync(
                userId, IsAdmin, IsVeterinarian, status);

            if (veterinarianId.HasValue)
            {
                appointments = appointments
                    .Where(a => a.VeterinarianId == veterinarianId.Value)
                    .ToList();
            }

            if (IsAdmin)
            {
                var vets = await _context.Veterinarians
                    .OrderBy(v => v.FullName)
                    .Select(v => new { v.Id, Display = $"Dr. {v.FullName} ({v.Specialty})" })
                    .ToListAsync();
                ViewBag.VeterinarianFilter = new SelectList(vets, "Id", "Display", veterinarianId);
            }

            ViewBag.SelectedStatus = status;
            ViewBag.SelectedVeterinarianId = veterinarianId;
            return View(appointments);
        }

        // GET: Appointments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.GetAppointmentByIdAsync(
                id.Value, userId, IsAdmin, IsVeterinarian);

            if (!result.Success)
            {
                return result.StatusCode == 403 ? Forbid() : NotFound();
            }

            return View(result.Data);
        }

        // GET: Appointments/Create
        public async Task<IActionResult> Create(int? veterinarianId = null, int? serviceId = null)
        {
            // Belirli bir hekim seçilip geldiyse ve hizmet seçilmediyse, o hekimin verdiği ilk aktif hizmeti otomatik seç
            if (veterinarianId.HasValue && !serviceId.HasValue)
            {
                serviceId = await _context.VeterinarianServices
                    .Where(vs => vs.VeterinarianId == veterinarianId.Value && vs.Service.IsActive)
                    .OrderBy(vs => vs.ServiceId)
                    .Select(vs => (int?)vs.ServiceId)
                    .FirstOrDefaultAsync();
            }

            await LoadBookingDropdownsAsync(selectedServiceId: serviceId, selectedVetId: veterinarianId);
            return View(new AppointmentCreateViewModel
            {
                VeterinarianId = veterinarianId ?? 0,
                ServiceId = serviceId ?? 0,
                Date = DateTime.Today.AddDays(1),
                Time = "10:00"
            });
        }

        // POST: Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            if (!TimeSpan.TryParse(model.Time, out var parsedTime))
            {
                ModelState.AddModelError(nameof(model.Time), "Geçerli bir saat giriniz (Örn: 10:30).");
            }

            if (ModelState.IsValid)
            {
                var userId = _userManager.GetUserId(User)!;
                var request = new CreateAppointmentRequestDto
                {
                    PetId = model.PetId,
                    ServiceId = model.ServiceId,
                    VeterinarianId = model.VeterinarianId,
                    AppointmentDate = model.Date.Date.Add(parsedTime),
                    Notes = model.Notes
                };

                var result = await _appointmentService.CreateAppointmentAsync(request, userId, IsAdmin);
                if (result.Success)
                {
                    TempData["SuccessMessage"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner hekim veya yönetici onayının ardından kesinleşecektir.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            }

            await LoadBookingDropdownsAsync(model.PetId, model.ServiceId, model.VeterinarianId);
            return View(model);
        }

        // GET: Appointments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.GetAppointmentByIdAsync(id.Value, userId, IsAdmin, IsVeterinarian);
            if (!result.Success)
                return result.StatusCode == 403 ? Forbid() : NotFound();

            var appt = result.Data!;
            if (!IsAdmin && (appt.OwnerId != userId || appt.Status != AppointmentStatus.Pending))
                return Forbid();

            var vm = new AppointmentCreateViewModel
            {
                PetId = appt.PetId,
                ServiceId = appt.ServiceId,
                VeterinarianId = appt.VeterinarianId,
                Date = appt.AppointmentDate.Date,
                Time = appt.AppointmentDate.ToString("HH:mm"),
                Notes = appt.Notes
            };

            ViewBag.AppointmentId = id.Value;
            await LoadBookingDropdownsAsync(vm.PetId, vm.ServiceId, vm.VeterinarianId);
            return View(vm);
        }

        // POST: Appointments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AppointmentCreateViewModel model)
        {
            if (!TimeSpan.TryParse(model.Time, out var parsedTime))
            {
                ModelState.AddModelError(nameof(model.Time), "Geçerli bir saat giriniz.");
            }

            if (ModelState.IsValid)
            {
                var userId = _userManager.GetUserId(User)!;
                var request = new CreateAppointmentRequestDto
                {
                    PetId = model.PetId,
                    ServiceId = model.ServiceId,
                    VeterinarianId = model.VeterinarianId,
                    AppointmentDate = model.Date.Date.Add(parsedTime),
                    Notes = model.Notes
                };

                var result = await _appointmentService.UpdateAppointmentAsync(id, request, userId, IsAdmin);
                if (result.Success)
                {
                    TempData["SuccessMessage"] = "Randevu güncellendi.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            }

            ViewBag.AppointmentId = id;
            await LoadBookingDropdownsAsync(model.PetId, model.ServiceId, model.VeterinarianId);
            return View(model);
        }

        // POST: Appointments/Approve/5 (Admin veya ilgili Veteriner)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Approve(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.ApproveAppointmentAsync(id, userId, IsAdmin);

            if (result.Success)
                TempData["SuccessMessage"] = "Randevu onaylandı.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage;

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/Reject/5 (Admin veya ilgili Veteriner)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.RejectAppointmentAsync(id, userId, IsAdmin, reason);

            if (result.Success)
                TempData["SuccessMessage"] = "Randevu reddedildi.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage;

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointments/Complete (Admin veya ilgili Veteriner - Muayene notu ekle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Complete(int id, string examinationNote)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.CompleteAppointmentWithNoteAsync(
                id, examinationNote, userId, IsAdmin);

            if (result.Success)
                TempData["SuccessMessage"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage;

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Appointments/Cancel/5 (Hayvan sahibi veya Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.CancelAppointmentAsync(id, userId, IsAdmin);

            if (result.Success)
                TempData["SuccessMessage"] = "Randevu iptal edildi.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage;

            return RedirectToAction(nameof(Index));
        }

        // GET: Appointments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.GetAppointmentByIdAsync(id.Value, userId, IsAdmin, IsVeterinarian);
            if (!result.Success)
                return result.StatusCode == 403 ? Forbid() : NotFound();

            if (!IsAdmin && result.Data!.OwnerId != userId)
                return Forbid();

            return View(result.Data);
        }

        // POST: Appointments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _appointmentService.DeleteAppointmentAsync(id, userId, IsAdmin);

            if (result.Success)
                TempData["SuccessMessage"] = "Randevu kaydı silindi.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage;

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadBookingDropdownsAsync(
            int? selectedPetId = null,
            int? selectedServiceId = null,
            int? selectedVetId = null)
        {
            var userId = _userManager.GetUserId(User)!;

            var petsQuery = _context.Pets.Include(p => p.Owner).AsQueryable();
            if (!IsAdmin)
            {
                petsQuery = petsQuery.Where(p => p.OwnerId == userId);
            }

            var pets = await petsQuery
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    Display = IsAdmin ? $"{p.Name} ({p.Species}) - {p.Owner.FullName}" : $"{p.Name} ({p.Species} / {p.Breed})"
                })
                .ToListAsync();

            ViewBag.Pets = new SelectList(pets, "Id", "Display", selectedPetId);

            var services = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    s.Id,
                    Display = $"{s.Name} ({s.Duration} dk - {s.Price:N2} TL)"
                })
                .ToListAsync();

            ViewBag.Services = new SelectList(services, "Id", "Display", selectedServiceId);

            var vets = await _context.Veterinarians
                .Where(v => v.IsActive)
                .OrderBy(v => v.FullName)
                .Select(v => new
                {
                    v.Id,
                    Display = $"Dr. {v.FullName} ({v.Specialty})"
                })
                .ToListAsync();

            ViewBag.Veterinarians = new SelectList(vets, "Id", "Display", selectedVetId);
        }
    }
}

