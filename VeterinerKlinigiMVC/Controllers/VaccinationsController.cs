using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize]
    public class VaccinationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VaccinationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVeterinarian => User.IsInRole("Veteriner");

        private async Task<Veterinarian?> GetCurrentVeterinarianAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.Veterinarians
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.UserId == userId);
        }

        // GET: Vaccinations
        public async Task<IActionResult> Index(int? petId = null)
        {
            var userId = _userManager.GetUserId(User);

            var query = _context.Vaccinations
                .Include(v => v.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(v => v.Veterinarian)
                .AsQueryable();

            if (!IsAdmin)
            {
                if (IsVeterinarian)
                {
                    var currentVet = await GetCurrentVeterinarianAsync();
                    if (currentVet == null)
                    {
                        ViewBag.CurrentVetName = null;
                        ViewBag.NoLinkedVetProfile = true;
                        return View(new List<Vaccination>());
                    }

                    ViewBag.CurrentVetName = currentVet.FullName;
                    query = query.Where(v => v.VeterinarianId == currentVet.Id);
                }
                else
                {
                    query = query.Where(v => v.Pet.OwnerId == userId);
                }
            }

            if (petId.HasValue)
            {
                query = query.Where(v => v.PetId == petId.Value);
            }

            var vaccinations = await query
                .OrderByDescending(v => v.DateAdministered)
                .ToListAsync();

            ViewBag.PetIdFilter = petId;
            return View(vaccinations);
        }

        // GET: Vaccinations/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var query = _context.Vaccinations
                .Include(v => v.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(v => v.Veterinarian)
                .Where(v => v.Id == id);

            if (!IsAdmin)
            {
                if (IsVeterinarian)
                {
                    var currentVet = await GetCurrentVeterinarianAsync();
                    if (currentVet == null)
                        return Forbid();

                    query = query.Where(v => v.VeterinarianId == currentVet.Id);
                }
                else
                {
                    query = query.Where(v => v.Pet.OwnerId == userId);
                }
            }

            var vaccination = await query.FirstOrDefaultAsync();
            if (vaccination == null)
                return NotFound();

            return View(vaccination);
        }

        // GET: Vaccinations/Create
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Create(int? petId = null)
        {
            int? lockedVetId = null;
            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null)
                {
                    TempData["ErrorMessage"] = "Aşı kaydı ekleyebilmek için hesabınızın bir veteriner profiline bağlı olması gerekir.";
                    return RedirectToAction(nameof(Index));
                }

                lockedVetId = currentVet.Id;
                ViewBag.LockedVeterinarianName = currentVet.FullName;
            }

            await LoadDropdownsAsync(petId, lockedVetId);
            return View(new Vaccination
            {
                PetId = petId ?? 0,
                VeterinarianId = lockedVetId,
                DateAdministered = DateTime.Today,
                NextDueDate = DateTime.Today.AddYears(1)
            });
        }

        // POST: Vaccinations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Create(
            [Bind("PetId,VaccineName,DateAdministered,NextDueDate,VeterinarianId,Notes")] Vaccination vaccination)
        {
            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null)
                    return Forbid();

                // Veteriner yalnızca kendi adına aşı kaydı oluşturabilir
                vaccination.VeterinarianId = currentVet.Id;
                ViewBag.LockedVeterinarianName = currentVet.FullName;
            }

            if (ModelState.IsValid)
            {
                _context.Vaccinations.Add(vaccination);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{vaccination.VaccineName}' aşı kaydı eklendi.";
                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(vaccination.PetId, vaccination.VeterinarianId);
            return View(vaccination);
        }

        // GET: Vaccinations/Edit/5
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var vaccination = await _context.Vaccinations.FindAsync(id);
            if (vaccination == null)
                return NotFound();

            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null || vaccination.VeterinarianId != currentVet.Id)
                    return Forbid();

                ViewBag.LockedVeterinarianName = currentVet.FullName;
            }

            await LoadDropdownsAsync(vaccination.PetId, vaccination.VeterinarianId);
            return View(vaccination);
        }

        // POST: Vaccinations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,PetId,VaccineName,DateAdministered,NextDueDate,VeterinarianId,Notes")] Vaccination vaccination)
        {
            if (id != vaccination.Id)
                return NotFound();

            var existing = await _context.Vaccinations.FindAsync(id);
            if (existing == null)
                return NotFound();

            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null || existing.VeterinarianId != currentVet.Id)
                    return Forbid();

                // Veteriner kaydı başka bir hekime devredemez
                vaccination.VeterinarianId = currentVet.Id;
                ViewBag.LockedVeterinarianName = currentVet.FullName;
            }

            if (ModelState.IsValid)
            {
                existing.PetId = vaccination.PetId;
                existing.VaccineName = vaccination.VaccineName;
                existing.DateAdministered = vaccination.DateAdministered;
                existing.NextDueDate = vaccination.NextDueDate;
                existing.VeterinarianId = vaccination.VeterinarianId;
                existing.Notes = vaccination.Notes;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(vaccination.PetId, vaccination.VeterinarianId);
            return View(vaccination);
        }

        // GET: Vaccinations/Delete/5
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var vaccination = await _context.Vaccinations
                .Include(v => v.Pet)
                .Include(v => v.Veterinarian)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vaccination == null)
                return NotFound();

            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null || vaccination.VeterinarianId != currentVet.Id)
                    return Forbid();
            }

            return View(vaccination);
        }

        // POST: Vaccinations/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vaccination = await _context.Vaccinations.FindAsync(id);
            if (vaccination == null)
                return NotFound();

            if (!IsAdmin && IsVeterinarian)
            {
                var currentVet = await GetCurrentVeterinarianAsync();
                if (currentVet == null || vaccination.VeterinarianId != currentVet.Id)
                    return Forbid();
            }

            _context.Vaccinations.Remove(vaccination);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadDropdownsAsync(int? selectedPetId = null, int? selectedVetId = null)
        {
            var pets = await _context.Pets
                .Include(p => p.Owner)
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    Display = $"{p.Name} ({p.Species}) - {p.Owner.FullName}"
                })
                .ToListAsync();

            ViewBag.Pets = new SelectList(pets, "Id", "Display", selectedPetId);

            var vets = await _context.Veterinarians
                .Where(v => v.IsActive)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            ViewBag.Veterinarians = new SelectList(vets, "Id", "FullName", selectedVetId);
        }
    }
}
