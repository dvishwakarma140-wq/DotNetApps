using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Services;
using System.Security.Claims;
using System.Security.Cryptography;

namespace SchoolManagement.Controllers
{
    public class AuthController : Controller
    {
        private readonly IConfiguration _config;
        private readonly JwtValidationService _jwtValidator;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IConfiguration config, JwtValidationService jwtValidator, ILogger<AuthController> logger)
        {
            _config = config;
            _jwtValidator = jwtValidator;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Generate anti-CSRF state and store in an HttpOnly cookie
            var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            Response.Cookies.Append("AuthState", state, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None, // Required for cross-origin POST callback
                MaxAge = TimeSpan.FromMinutes(10)
            });

            var authority = _config["ZeroLogin:Authority"];
            var clientId = _config["ZeroLogin:ClientId"];

            ViewBag.LoginUrl = $"{authority}/Account/Login?clientId={Uri.EscapeDataString(clientId!)}&state={state}";
            return View();
        }

        [HttpPost("/signIn")]
        [IgnoreAntiforgeryToken] // Cross-origin POST from IdP; protected via CSRF 'state' + JWT signature
        public async Task<IActionResult> SignIn([FromForm] string token, [FromForm] string? state)
        {
            var expectedState = Request.Cookies["AuthState"];
            Response.Cookies.Delete("AuthState");

            if (string.IsNullOrEmpty(expectedState) || expectedState != state)
            {
                _logger.LogWarning("State mismatch during /signIn callback.");
                ViewBag.Error = "Invalid authentication state (CSRF check failed).";
                return View("AuthError");
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                ViewBag.Error = "No authentication token received.";
                return View("AuthError");
            }

            var principal = _jwtValidator.ValidateToken(token, out string error);
            if (principal == null)
            {
                _logger.LogWarning("JWT validation failed: {Error}", error);
                ViewBag.Error = error;
                return View("AuthError");
            }

            // Create local session cookie
            var claimsIdentity = new ClaimsIdentity(principal.Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                new AuthenticationProperties { IsPersistent = true });

            _logger.LogInformation("User {User} authenticated via App ZeroLogin 1.", principal.Identity?.Name);

            // Close popup and redirect parent window to Dashboard
            return View("PopupComplete");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
    }
}
