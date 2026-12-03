




using System.Net.Mail;
using System.Security.Claims;
using ASPProject.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{

    public class AccountController : Controller
    {
        private static readonly string[] ValidRoles = { "Admin", "Teacher", "Student" };

        private readonly MyDBContest _db;

        public AccountController(MyDBContest db)
        {
            _db = db;
        }

        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> Login(string? role, string? tab, string? returnUrl)
        {
            // লগইন পেজ সবসময় আগে: পুরনো লগইন থাকলে বাতিল হবে
            if (User.Identity?.IsAuthenticated == true)
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return View(new AuthPageViewModel
            {
                ActiveRole = NormalizeRole(role),
                ActiveTab = tab == "register" ? "register" : "login",
                ReturnUrl = returnUrl,
                Success = TempData["Success"] as string
            });
        }

        // POST: /Account/Login
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            var role = NormalizeRole(model.Role);

            if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Password))
                return Fail(role, "login", "Email and password are required.", email: model.Email, returnUrl: model.ReturnUrl);

            var email = model.Email.Trim().ToLowerInvariant();

            // The same email can exist several times, so check every account with this email
            var accounts = await _db.AppUsers.Where(u => u.Email == email).ToListAsync();

            // 1) account in the selected role with a matching password
            var user = accounts.FirstOrDefault(u =>
                u.Role == role && BCrypt.Net.BCrypt.Verify(model.Password, u.PasswordHash));

            if (user == null)
            {
                // 2) password matches an account in a different role: tell the user which tab to use
                var otherRole = accounts.FirstOrDefault(u =>
                    BCrypt.Net.BCrypt.Verify(model.Password, u.PasswordHash));

                if (otherRole != null)
                    return Fail(role, "login",
                        $"This account is registered as {otherRole.Role}. Please use the {otherRole.Role} tab to sign in.",
                        email: model.Email, returnUrl: model.ReturnUrl);

                return Fail(role, "login", "Invalid email or password.", email: model.Email, returnUrl: model.ReturnUrl);
            }

            await SignInUser(user, model.RememberMe);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            // CHANGED: Admin sees the Students list, everyone else goes to their own Profile
            return LandingFor(user);
        }

        // POST: /Account/Register
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            var role = NormalizeRole(model.Role);

            if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Email))
                return Fail(role, "register", "Name and email are required.", model.FullName, model.Email);

            var name = model.FullName.Trim();
            var email = model.Email.Trim().ToLowerInvariant();

            if (!IsValidEmail(email))
                return Fail(role, "register", "Please enter a valid email address.", name, model.Email);

            if (string.IsNullOrEmpty(model.Password) || model.Password.Length < 6)
                return Fail(role, "register", "Password must be at least 6 characters.", name, model.Email);

            if (model.Password != model.ConfirmPassword)
                return Fail(role, "register", "Passwords do not match.", name, model.Email);

            // No duplicate-email check: the same email may be used multiple times

            var newUser = new AppUser
            {
                FullName = name,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Role = role,
                CreatedAt = DateTime.UtcNow
            };

            _db.AppUsers.Add(newUser);
            await _db.SaveChangesAsync();

            // Sign the new user in right away
            await SignInUser(newUser, false);

            // CHANGED: Admin sees the Students list, everyone else goes to their own Profile
            return LandingFor(newUser);
        }

        // POST: /Account/Logout
        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // After logout go back to the Login / Registration page
            return RedirectToAction(nameof(Login));
        }

        [HttpGet, AllowAnonymous]
        public IActionResult AccessDenied() => View();

        // ---------- helpers ----------

        // CHANGED: where a user lands after login or registration
        // Everyone lands on the Home page after login or registration
        private IActionResult LandingFor(AppUser user) =>
            RedirectToAction("Index", "Home");

        private async Task SignInUser(AppUser user, bool remember)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = remember });
        }

        private IActionResult Fail(string role, string tab, string error,
                                   string? fullName = null, string? email = null, string? returnUrl = null)
        {
            return View("Login", new AuthPageViewModel
            {
                ActiveRole = role,
                ActiveTab = tab,
                Error = error,
                FullName = fullName,
                Email = email,
                ReturnUrl = returnUrl
            });
        }

        private static string NormalizeRole(string? role) =>
            ValidRoles.FirstOrDefault(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)) ?? "Student";

        private static bool IsValidEmail(string email)
        {
            try { return new MailAddress(email).Address == email; }
            catch { return false; }
        }
    }
}