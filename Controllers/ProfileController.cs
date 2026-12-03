



using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    [Authorize]   // only logged-in users can open a profile
    public class ProfileController : Controller
    {
        private readonly MyDBContest _db;

        public ProfileController(MyDBContest db)
        {
            _db = db;
        }

        // GET: /Profile
        public async Task<IActionResult> Index()
        {
            var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idText, out var userId))
                return RedirectToAction("Login", "Account");

            // Always load the signed-in user's own record, so nobody can view another profile
            var user = await _db.AppUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                return RedirectToAction("Login", "Account");

            return View(user);
        }
    }
}