

using ASPProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly MyDBContest _db;

        public HomeController(MyDBContest db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var admin = User.IsInRole("Admin");

            ViewBag.Students = admin ? await _db.Students.CountAsync() : 0;
            ViewBag.Categories = await _db.CourseCategories.CountAsync();
            ViewBag.Courses = await _db.Courses.CountAsync(c => admin || c.Status == CourseOptions.Active || c.Status == CourseOptions.Paused);
            ViewBag.Teachers = await _db.Teachers.CountAsync(t => admin || t.Status != "Inactive");

            return View();
        }
    }
}