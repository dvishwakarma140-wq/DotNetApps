using App_ZeroLogin.Data;
using App_ZeroLogin.Models;
using App_ZeroLogin.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App_ZeroLogin.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IDataProtector _protector;
        private readonly JwtTokenService _jwtService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
        AppDbContext db,
        IDataProtectionProvider protectionProvider,
        JwtTokenService jwtService,
        IPasswordHasher<User> passwordHasher,
        ILogger<AccountController> logger)
        {
            _db = db;
            _protector = protectionProvider.CreateProtector("AppZeroLogin1.ClientSecrets.v1");
            _jwtService = jwtService;
            _passwordHasher = passwordHasher;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Login([FromQuery] string? clientId, [FromQuery] string? state)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                _logger.LogWarning("Login attempt missing clientId.");
                return BadRequest("Missing required parameter: clientId.");
            }

            var app = await _db.RegisteredApplications
                .FirstOrDefaultAsync(a => a.ClientId == clientId);
            //.FirstOrDefaultAsync(a => a.ClientId == clientId);

            if (app == null || !app.IsActive)
            {
                _logger.LogWarning("Rejected login for invalid or inactive ClientId: {ClientId}", clientId);
                return Unauthorized("Invalid or inactive application ClientID.");
            }

            var model = new LoginViewModel
            {
                ClientId = clientId,
                State = state,
                ApplicationName = app.ApplicationName
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            var app = await _db.RegisteredApplications
                .FirstOrDefaultAsync(a => a.ClientId == model.ClientId);

            if (app == null || !app.IsActive)
            {
                _logger.LogWarning("Rejected POST login for invalid/inactive ClientId: {ClientId}", model.ClientId);
                return Unauthorized("Invalid or inactive application ClientID.");
            }

            model.ApplicationName = app.ApplicationName;

            if (!ModelState.IsValid)
                return View(model);

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Username == model.Username && u.IsActive);

            if (user == null ||
                _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning("Failed login attempt for user {Username} on app {ClientId}", model.Username, model.ClientId);
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            string plainSecret;
            try
            {
                plainSecret = _protector.Unprotect(app.EncryptedSecret);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to decrypt ClientSecret for {ClientId}", app.ClientId);
                return StatusCode(500, "Identity provider configuration error.");
            }

            var jwt = _jwtService.GenerateToken(user, app, plainSecret);

            _logger.LogInformation("User {Username} authenticated for {ClientId}. Posting JWT to {Callback}",
                user.Username, app.ClientId, app.CallbackUrl);

            return View("PostRedirect", new PostRedirectViewModel
            {
                CallbackUrl = app.CallbackUrl,
                Token = jwt,
                State = model.State ?? string.Empty
            });
        }
    }
}
