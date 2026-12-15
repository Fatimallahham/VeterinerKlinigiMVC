using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.ViewModels;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers
{
    [Authorize]
    public class McpSettingsController : Controller
    {
        private readonly IApiTokenService _tokenService;
        private readonly UserManager<ApplicationUser> _userManager;

        public McpSettingsController(
            IApiTokenService tokenService,
            UserManager<ApplicationUser> userManager)
        {
            _tokenService = tokenService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User)!;
            var user = await _userManager.FindByIdAsync(userId);
            var token = await _tokenService.GetOrCreateTokenAsync(userId);
            var roles = user != null ? (await _userManager.GetRolesAsync(user)).ToList() : new List<string>();

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var vm = new McpSettingsViewModel
            {
                ApiToken = token,
                McpEndpointUrl = $"{baseUrl}/mcp",
                UserEmail = user?.Email ?? string.Empty,
                UserRoles = roles
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Regenerate()
        {
            var userId = _userManager.GetUserId(User)!;
            await _tokenService.RegenerateTokenAsync(userId);
            TempData["SuccessMessage"] = "Yeni MCP API anahtarınız oluşturuldu. Eski anahtar artık geçersizdir.";
            return RedirectToAction(nameof(Index));
        }
    }
}

