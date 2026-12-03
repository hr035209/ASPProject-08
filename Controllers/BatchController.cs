

using ASPProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class BatchController : Controller
    {
        private readonly MyDBContest _db;

        public BatchController(MyDBContest db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var batches = await _db.Batches.AsNoTracking().OrderBy(b => b.Name).ToListAsync();

            var courseIds = batches.Where(b => b.CourseId != null).Select(b => b.CourseId!.Value).Distinct().ToList();
            var courses = await _db.Courses.AsNoTracking()
                .Include(c => c.Category)
                .Where(c => courseIds.Contains(c.Id))
                .ToListAsync();

            var counts = await _db.Students.AsNoTracking()
                .GroupBy(s => s.BatchId)
                .Select(g => new { BatchId = g.Key, All = g.Count(), Present = g.Count(x => x.Stage == StudentOptions.Present) })
                .ToListAsync();

            var rows = batches.Select(b =>
            {
                var course = courses.FirstOrDefault(c => c.Id == b.CourseId);
                var n = counts.FirstOrDefault(c => c.BatchId == b.Id);

                return new BatchRow
                {
                    Batch = b,
                    CourseTitle = course?.Title ?? "",
                    CategoryName = course?.Category?.Name ?? "",
                    StudentCount = n?.All ?? 0,
                    PresentCount = n?.Present ?? 0
                };
            }).ToList();

            return View(rows);
        }

        public async Task<IActionResult> Create()
        {
            await LoadCourses(null);
            return View(new Batch());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,CourseId,Shift,StartDate,Capacity,Status")] Batch batch)
        {
            await Validate(batch, null);

            if (!ModelState.IsValid)
            {
                await LoadCourses(batch.CourseId);
                return View(batch);
            }

            _db.Batches.Add(batch);
            Log("Added batch", batch.Name);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Batch added.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var batch = await _db.Batches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
            if (batch == null) return NotFound();

            await LoadCourses(batch.CourseId);
            return View(batch);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,CourseId,Shift,StartDate,Capacity,Status")] Batch batch)
        {
            if (id != batch.Id) return NotFound();

            await Validate(batch, id);

            if (!ModelState.IsValid)
            {
                await LoadCourses(batch.CourseId);
                return View(batch);
            }

            var existing = await _db.Batches.FirstOrDefaultAsync(b => b.Id == id);
            if (existing == null) return NotFound();

            existing.Name = batch.Name;
            existing.CourseId = batch.CourseId;
            existing.Shift = batch.Shift;
            existing.StartDate = batch.StartDate;
            existing.Capacity = batch.Capacity;
            existing.Status = batch.Status;

            Log("Edited batch", existing.Name);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Batch updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var batch = await _db.Batches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
            if (batch == null) return NotFound();

            ViewBag.StudentCount = await _db.Students.CountAsync(s => s.BatchId == id);
            return View(batch);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var batch = await _db.Batches.FirstOrDefaultAsync(b => b.Id == id);
            if (batch == null) return RedirectToAction(nameof(Index));

            if (await _db.Students.AnyAsync(s => s.BatchId == id))
            {
                TempData["Error"] = "This batch still has students. Move them to another batch first.";
                return RedirectToAction(nameof(Index));
            }

            _db.Batches.Remove(batch);
            Log("Deleted batch", batch.Name);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Batch deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------

        private async Task Validate(Batch b, int? ignoreId)
        {
            b.Name = (b.Name ?? "").Trim();
            var other = ignoreId ?? 0;

            if (b.Name.Length > 0 && await _db.Batches.AnyAsync(x => x.Name.ToLower() == b.Name.ToLower() && x.Id != other))
                ModelState.AddModelError(nameof(b.Name), "A batch with this name already exists.");

            if (!StudentOptions.Shifts.Contains(b.Shift))
                ModelState.AddModelError(nameof(b.Shift), "Choose a valid shift.");

            if (!StudentOptions.BatchStatuses.Contains(b.Status))
                ModelState.AddModelError(nameof(b.Status), "Choose a valid status.");

            if (b.CourseId.HasValue && !await _db.Courses.AnyAsync(c => c.Id == b.CourseId.Value))
                ModelState.AddModelError(nameof(b.CourseId), "Choose a valid course.");
        }

        // The courses, grouped by category, for the course list of the form
        private async Task LoadCourses(int? selectedId)
        {
            var courses = await _db.Courses.AsNoTracking()
                .Include(c => c.Category)
                .OrderBy(c => c.Category!.Name)
                .ThenBy(c => c.Title)
                .ToListAsync();

            var groups = new Dictionary<string, SelectListGroup>();

            ViewBag.Courses = courses.Select(c =>
            {
                var name = c.Category?.Name ?? "Other";
                if (!groups.TryGetValue(name, out var group))
                    groups[name] = group = new SelectListGroup { Name = name };

                return new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Title,
                    Selected = c.Id == selectedId,
                    Group = group
                };
            }).ToList();
        }

        private void Log(string action, string item)
        {
            _db.CourseActivities.Add(new CourseActivity
            {
                At = DateTime.UtcNow,
                UserName = User.Identity?.Name ?? "Unknown",
                Action = action,
                Item = item.Length <= 300 ? item : item[..300]
            });
        }
    }
}