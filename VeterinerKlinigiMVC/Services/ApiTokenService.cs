using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Services
{
    public interface IApiTokenService
    {
        Task<string> GetOrCreateTokenAsync(string userId);
        Task<string> RegenerateTokenAsync(string userId);
        Task<ApplicationUser?> ValidateTokenAsync(string token);
    }

    public class ApiTokenService : IApiTokenService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApiTokenService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<string> GetOrCreateTokenAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId)
                ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

            if (string.IsNullOrWhiteSpace(user.McpApiKey))
            {
                user.McpApiKey = GenerateSecureToken();
                await _userManager.UpdateAsync(user);
            }

            return user.McpApiKey;
        }

        public async Task<string> RegenerateTokenAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId)
                ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

            user.McpApiKey = GenerateSecureToken();
            await _userManager.UpdateAsync(user);

            return user.McpApiKey;
        }

        public async Task<ApplicationUser?> ValidateTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var trimmed = token.Trim();
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.McpApiKey == trimmed);
        }

        private static string GenerateSecureToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            return "vet_" + Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}

