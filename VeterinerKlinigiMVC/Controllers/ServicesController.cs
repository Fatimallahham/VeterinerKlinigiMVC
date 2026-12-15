using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Services
        public async Task<IActionResult> Index()
        {
            var services = await _context.Services
                .Include(s => s.Clinic)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(services);
        }

        // GET: Services/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services
                .Include(s => s.Clinic)
                .Include(s => s.VeterinarianServices)
                    .ThenInclude(vs => vs.Veterinarian)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            return View(service);
        }

        // GET: Services/Create
        public async Task<IActionResult> Create()
        {
            await LoadClinicsAsync();
            return View(new Service { Duration = 30, IsActive = true });
        }

        // POST: Services/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,Duration,Price,IsActive,ClinicId")] Service service)
        {
            if (ModelState.IsValid)
            {
                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{service.Name}' hizmeti eklendi.";
                return RedirectToAction(nameof(Index));
            }

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // GET: Services/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services.FindAsync(id);
            if (service == null)
                return NotFound();

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // POST: Services/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Description,Duration,Price,IsActive,ClinicId")] Service service)
        {
            if (id != service.Id)
                return NotFound();

            var existingService = await _context.Services.FindAsync(id);
            if (existingService == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existingService.Name = service.Name;
                existingService.Description = service.Description;
                existingService.Duration = service.Duration;
                existingService.Price = service.Price;
                existingService.IsActive = service.IsActive;
                existingService.ClinicId = service.ClinicId;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{existingService.Name}' hizmeti güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // GET: Services/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services
                .Include(s => s.Clinic)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            return View(service);
        }

        // POST: Services/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _context.Services
                .Include(s => s.Appointments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            if (service.Appointments.Any())
            {
                TempData["ErrorMessage"] = "Bu hizmete ait randevu kayıtları bulunduğu için silinemez. Bunun yerine pasif hale getirebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadClinicsAsync(int? selectedId = null)
        {
            var clinics = await _context.Clinics
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedId);
        }
    }
}