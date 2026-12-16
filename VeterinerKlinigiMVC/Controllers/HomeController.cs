using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.ViewModels;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVeterinarianService _veterinarianService;

        public HomeController(
            ApplicationDbContext context,
            IVeterinarianService veterinarianService)
        {
            _context = context;
            _veterinarianService = veterinarianService;
        }

        public async Task<IActionResult> Index()
        {
            var services = await _veterinarianService.GetActiveServicesAsync();
            var vets = await _veterinarianService.GetVeterinariansAsync(onlyActive: true);
            var clinics = await _context.Clinics
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Id)
                .ToListAsync();

            var vm = new HomeViewModel
            {
                PrimaryClinic = clinics.FirstOrDefault(),
                Clinics = clinics,
                Services = services,
                Veterinarians = vets,
                TotalPets = await _context.Pets.CountAsync(),
                TotalVeterinarians = vets.Count,
                TotalServices = services.Count,
                TotalCompletedAppointments = await _context.Appointments
                    .CountAsync(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Approved)
            };

            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
