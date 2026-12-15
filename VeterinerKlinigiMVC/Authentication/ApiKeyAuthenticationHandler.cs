using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Authentication
{
    public static class ApiKeyAuthenticationDefaults
    {
        public const string AuthenticationScheme = "ApiKey";
        public const string CombinedPolicy = "CookieOrApiKey";
    }

    public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IApiTokenService _tokenService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IApiTokenService tokenService,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _tokenService = tokenService;
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? token = null;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var headerVal = authHeader.ToString();
                if (headerVal.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    token = headerVal["Bearer ".Length..].Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(token) &&
                Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
            {
                token = apiKeyHeader.ToString().Trim();
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                return AuthenticateResult.NoResult();
            }

            var user = await _tokenService.ValidateTokenAsync(token);
            if (user == null)
            {
                return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş API anahtarı.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new("FullName", user.FullName)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer realm=\"VeterinerKlinigiMVC\"";
            return Task.CompletedTask;
        }
    }
}

