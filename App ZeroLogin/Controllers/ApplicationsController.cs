using App_ZeroLogin.Data;
using App_ZeroLogin.Models;
using App_ZeroLogin.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App_ZeroLogin.Controllers
{
    public class ApplicationsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IDataProtector _protector;

        public ApplicationsController(AppDbContext db, IDataProtectionProvider protectionProvider)
        {
            _db = db;
            _protector = protectionProvider.CreateProtector("AppZeroLogin1.ClientSecrets.v1");
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var apps = await _db.RegisteredApplications
                .OrderByDescending(a => a.CreatedDate)
                .ToListAsync();
            //.ToListAsync();
            return View(apps);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new RegisterApplicationViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RegisterApplicationViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var clientId = SecretGenerator.GenerateClientId();
            var plainSecret = SecretGenerator.Generate32CharSecret();

            var app = new RegisteredApplication
            {
                ApplicationName = model.ApplicationName,
                ClientId = clientId,
                EncryptedSecret = _protector.Protect(plainSecret),
                CallbackUrl = model.CallbackUrl,
                CreatedDate = DateTime.UtcNow,
                IsActive = true
            };

            _db.RegisteredApplications.Add(app);
            await _db.SaveChangesAsync();

            // Display secret ONCE via TempData
            TempData["NewClientId"] = clientId;
            TempData["NewClientSecret"] = plainSecret;
            TempData["NewAppName"] = app.ApplicationName;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var app = await _db.RegisteredApplications.FindAsync(id);
            if (app != null)
            {
                app.IsActive = !app.IsActive;
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RotateSecret(int id)
        {
            var app = await _db.RegisteredApplications.FindAsync(id);
            if (app != null)
            {
                var newSecret = SecretGenerator.Generate32CharSecret();
                app.EncryptedSecret = _protector.Protect(newSecret);
                await _db.SaveChangesAsync();

                TempData["NewClientId"] = app.ClientId;
                TempData["NewClientSecret"] = newSecret;
                TempData["NewAppName"] = $"{app.ApplicationName} (Rotated)";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
