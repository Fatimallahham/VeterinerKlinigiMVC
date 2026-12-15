using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clinics = await _context.Clinics
                .Include(c => c.Services)
                .Include(c => c.Veterinarians)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(clinics);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var clinic = await _context.Clinics
                .Include(c => c.Services)
                .Include(c => c.Veterinarians)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clinic == null)
                return NotFound();

            return View(clinic);
        }

        public IActionResult Create()
        {
            return View(new Clinic());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Address,Phone,Email,OpeningTime,ClosingTime,WorkingDays,Description,IsActive")] Clinic clinic)
        {
            if (ModelState.IsValid)
            {
                _context.Clinics.Add(clinic);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{clinic.Name}' kliniği oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            return View(clinic);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
                return NotFound();

            return View(clinic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Address,Phone,Email,OpeningTime,ClosingTime,WorkingDays,Description,IsActive")] Clinic clinic)
        {
            if (id != clinic.Id)
                return NotFound();

            var existing = await _context.Clinics.FindAsync(id);
            if (existing == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existing.Name = clinic.Name;
                existing.Address = clinic.Address;
                existing.Phone = clinic.Phone;
                existing.Email = clinic.Email;
                existing.OpeningTime = clinic.OpeningTime;
                existing.ClosingTime = clinic.ClosingTime;
                existing.WorkingDays = clinic.WorkingDays;
                existing.Description = clinic.Description;
                existing.IsActive = clinic.IsActive;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{existing.Name}' kliniği güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(clinic);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == id);
            if (clinic == null)
                return NotFound();

            return View(clinic);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
                return NotFound();

            _context.Clinics.Remove(clinic);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Klinik kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}

