using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.ViewModels;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IAppointmentService appointmentService)
        {
            _context = context;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        // GET: Admin
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var revenueReport = await _appointmentService.GetRevenueReportAsync();
            var recentAppointments = (await _appointmentService.GetAppointmentsForUserAsync(
                _userManager.GetUserId(User)!, isAdmin: true, isVeterinarian: false))
                .Take(10)
                .ToList();

            var vm = new AdminDashboardViewModel
            {
                TotalClinics = await _context.Clinics.CountAsync(),
                TotalServices = await _context.Services.CountAsync(),
                TotalVeterinarians = await _context.Veterinarians.CountAsync(),
                TotalPets = await _context.Pets.CountAsync(),
                TotalUsers = await _userManager.Users.CountAsync(),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ApprovedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Approved),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed),
                UpcomingVaccinations = await _context.Vaccinations.CountAsync(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today),
                TotalRevenue = revenueReport.GrandTotalRevenue,
                RecentAppointments = recentAppointments
            };

            return View(vm);
        }

        // GET: Admin/Reports
        public async Task<IActionResult> Reports(DateTime? startDate = null, DateTime? endDate = null)
        {
            var report = await _appointmentService.GetRevenueReportAsync(startDate, endDate);
            return View(report);
        }

        // GET: Admin/Users
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .ToListAsync();

            var vets = await _context.Veterinarians
                .Where(v => v.UserId != null)
                .ToListAsync();

            var list = new List<UserRoleViewModel>();
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                var linkedVet = vets.FirstOrDefault(v => v.UserId == u.Id);
                list.Add(new UserRoleViewModel
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? u.UserName ?? string.Empty,
                    Roles = roles.ToList(),
                    LinkedVeterinarianId = linkedVet?.Id,
                    LinkedVeterinarianName = linkedVet?.FullName
                });
            }

            return View(list);
        }

        // POST: Admin/SetUserRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetUserRole(string userId, string role)
        {
            string[] allowedRoles = { "Admin", "Veteriner", "Üye" };
            if (!allowedRoles.Contains(role))
            {
                TempData["ErrorMessage"] = "Geçersiz rol.";
                return RedirectToAction(nameof(Users));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (user.Id == currentUserId && role != "Admin")
            {
                TempData["ErrorMessage"] = "Kendi Admin yetkinizi kaldıramazsınız.";
                return RedirectToAction(nameof(Users));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Any())
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            await _userManager.AddToRoleAsync(user, role);
            TempData["SuccessMessage"] = $"{user.Email} kullanıcısının rolü '{role}' olarak güncellendi.";
            return RedirectToAction(nameof(Users));
        }
    }
}

