using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxPhotoBytes = 5 * 1024 * 1024; // 5 MB

        public PetsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        private bool IsStaff => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        // Kullanıcının kendi hayvanlarını (Admin/Veteriner tüm hayvanları) listeleme
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var query = _context.Pets
                .Include(p => p.Owner)
                .Include(p => p.Vaccinations)
                .AsQueryable();

            if (!IsStaff)
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pets = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(pets);
        }

        // Hayvan detayları (aşı ve randevu geçmişiyle birlikte)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var query = _context.Pets
                .Include(p => p.Owner)
                .Include(p => p.Vaccinations)
                    .ThenInclude(v => v.Veterinarian)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Service)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Veterinarian)
                .Where(p => p.Id == id);

            if (!IsStaff)
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pet = await query.FirstOrDefaultAsync();

            if (pet == null)
                return NotFound();

            // Veteriner (Admin değilse) yalnızca kendi adına kayıtlı aşıları ve randevuları görebilir
            if (!User.IsInRole("Admin") && User.IsInRole("Veteriner"))
            {
                var currentVetId = await _context.Veterinarians
                    .AsNoTracking()
                    .Where(v => v.UserId == userId)
                    .Select(v => (int?)v.Id)
                    .FirstOrDefaultAsync();

                pet.Vaccinations = currentVetId.HasValue
                    ? pet.Vaccinations.Where(v => v.VeterinarianId == currentVetId.Value).ToList()
                    : new List<Vaccination>();

                pet.Appointments = currentVetId.HasValue
                    ? pet.Appointments.Where(a => a.VeterinarianId == currentVetId.Value).ToList()
                    : new List<Appointment>();
            }

            return View(pet);
        }

        // GET: Hayvan ekleme
        public IActionResult Create()
        {
            return View(new Pet { BirthDate = DateTime.Today.AddYears(-1), Weight = 3.0m });
        }

        // POST: Hayvan ekleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Species,Breed,BirthDate,Weight")] Pet pet,
            IFormFile? photoFile)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return Challenge();

            pet.OwnerId = userId;

            ModelState.Remove(nameof(Pet.OwnerId));
            ModelState.Remove(nameof(Pet.Owner));

            if (photoFile != null && photoFile.Length > 0)
            {
                var (savedPath, error) = await SavePhotoAsync(photoFile);
                if (error != null)
                {
                    ModelState.AddModelError("photoFile", error);
                }
                else
                {
                    pet.PhotoPath = savedPath;
                }
            }

            if (ModelState.IsValid)
            {
                _context.Pets.Add(pet);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{pet.Name}' başarıyla kaydedildi.";
                return RedirectToAction(nameof(Index));
            }

            return View(pet);
        }

        // GET: Hayvan düzenleme
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var query = _context.Pets.Where(p => p.Id == id);
            if (!User.IsInRole("Admin"))
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pet = await query.FirstOrDefaultAsync();
            if (pet == null)
                return NotFound();

            return View(pet);
        }

        // POST: Hayvan düzenleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Species,Breed,BirthDate,Weight")] Pet pet,
            IFormFile? photoFile)
        {
            if (id != pet.Id)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var query = _context.Pets.Where(p => p.Id == id);
            if (!User.IsInRole("Admin"))
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var existingPet = await query.FirstOrDefaultAsync();
            if (existingPet == null)
                return NotFound();

            ModelState.Remove(nameof(Pet.OwnerId));
            ModelState.Remove(nameof(Pet.Owner));

            if (photoFile != null && photoFile.Length > 0)
            {
                var (savedPath, error) = await SavePhotoAsync(photoFile);
                if (error != null)
                {
                    ModelState.AddModelError("photoFile", error);
                }
                else
                {
                    DeletePhotoIfExists(existingPet.PhotoPath);
                    existingPet.PhotoPath = savedPath;
                }
            }

            if (ModelState.IsValid)
            {
                existingPet.Name = pet.Name;
                existingPet.Species = pet.Species;
                existingPet.Breed = pet.Breed;
                existingPet.BirthDate = pet.BirthDate;
                existingPet.Weight = pet.Weight;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"'{existingPet.Name}' bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            pet.PhotoPath = existingPet.PhotoPath;
            return View(pet);
        }

        // GET: Hayvan silme
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);

            var query = _context.Pets
                .Include(p => p.Owner)
                .Where(p => p.Id == id);

            if (!User.IsInRole("Admin"))
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pet = await query.FirstOrDefaultAsync();
            if (pet == null)
                return NotFound();

            return View(pet);
        }

        // POST: Hayvan silme
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);

            var query = _context.Pets
                .Include(p => p.Appointments)
                .Where(p => p.Id == id);

            if (!User.IsInRole("Admin"))
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pet = await query.FirstOrDefaultAsync();
            if (pet == null)
                return NotFound();

            if (pet.Appointments.Any())
            {
                _context.Appointments.RemoveRange(pet.Appointments);
            }

            DeletePhotoIfExists(pet.PhotoPath);
            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(string? Path, string? Error)> SavePhotoAsync(IFormFile file)
        {
            if (file.Length > MaxPhotoBytes)
                return (null, "Fotoğraf boyutu en fazla 5 MB olabilir.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return (null, "Yalnızca .jpg, .jpeg, .png, .webp veya .gif dosyaları yüklenebilir.");

            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return ($"/uploads/pets/{fileName}", null);
        }

        private void DeletePhotoIfExists(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_environment.WebRootPath, trimmed);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
}
