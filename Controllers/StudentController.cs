

using ASPProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    // The student pages are for the Admin only
    [Authorize(Roles = "Admin")]
    public class StudentController : Controller
    {
        private readonly MyDBContest _context;

        public StudentController(MyDBContest context)
        {
            _context = context;
        }

        // GET: /Student
        public async Task<IActionResult> Index()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var monthStart = new DateOnly(today.Year, today.Month, 1);

            var vm = new StudentIndexViewModel
            {
                TotalStudents = await _context.Students.CountAsync(),
                ActiveStudents = await _context.Students.CountAsync(s => s.Status == StudentOptions.Active),
                InactiveStudents = await _context.Students.CountAsync(s => s.Status != StudentOptions.Active),
                BatchCount = await _context.Batches.CountAsync(),
                CourseCount = await _context.Courses.CountAsync(),
                JoinedThisMonth = await _context.Students.CountAsync(s => s.EnrolledOn >= monthStart),
                LeftThisMonth = await _context.Students.CountAsync(s => s.LeftOn != null && s.LeftOn >= monthStart),

                CategoryOptions = await _context.CourseCategories.AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new FilterOption { Id = c.Id, Name = c.Name })
                    .ToListAsync(),

                CourseOptions = await _context.Courses.AsNoTracking()
                    .OrderBy(c => c.Title)
                    .Select(c => new FilterOption { Id = c.Id, Name = c.Title })
                    .ToListAsync(),

                BatchOptions = await _context.Batches.AsNoTracking()
                    .OrderBy(b => b.Name)
                    .Select(b => new FilterOption { Id = b.Id, Name = b.Name })
                    .ToListAsync(),

                Locations = await _context.Students.AsNoTracking()
                    .Where(s => s.Address != null && s.Address != "")
                    .Select(s => s.Address!)
                    .Distinct()
                    .OrderBy(a => a)
                    .Take(100)
                    .ToListAsync()
            };

            return View(vm);
        }

        // GET: /Student/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students.AsNoTracking()
                .Include(s => s.Batch)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (student == null) return NotFound();

            if (student.Batch?.CourseId is int courseId)
            {
                var course = await _context.Courses.AsNoTracking()
                    .Include(c => c.Category)
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                ViewBag.CourseTitle = course?.Title;
                ViewBag.CategoryName = course?.Category?.Name;
            }

            return View(student);
        }

        // GET: /Student/Create
        public async Task<IActionResult> Create()
        {
            await LoadBatches(null);
            return View(new Student());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FullName,FatherName,Gender,Phone,Address,EnrolledOn,BatchId,Status,Stage,LeftOn,LeaveReason")] Student student)
        {
            await Validate(student, null);

            if (!ModelState.IsValid)
            {
                await LoadBatches(student.BatchId);
                return View(student);
            }

            student.UpdatedBy = User.Identity?.Name;
            _context.Students.Add(student);
            Log("Added student", student.FullName);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Student added.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Student/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (student == null) return NotFound();

            await LoadBatches(student.BatchId);
            return View(student);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,FullName,FatherName,Gender,Phone,Address,EnrolledOn,BatchId,Status,Stage,LeftOn,LeaveReason")] Student student)
        {
            if (id != student.Id) return NotFound();

            await Validate(student, id);

            if (!ModelState.IsValid)
            {
                await LoadBatches(student.BatchId);
                return View(student);
            }

            var existing = await _context.Students.FirstOrDefaultAsync(s => s.Id == id);
            if (existing == null) return NotFound();

            existing.FullName = student.FullName;
            existing.FatherName = student.FatherName;
            existing.Gender = student.Gender;
            existing.Phone = student.Phone;
            existing.Address = student.Address;
            existing.EnrolledOn = student.EnrolledOn;
            existing.BatchId = student.BatchId;
            existing.Status = student.Status;
            existing.Stage = student.Stage;
            existing.LeftOn = student.LeftOn;
            existing.LeaveReason = student.LeaveReason;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = User.Identity?.Name;

            Log("Edited student", existing.FullName);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Student updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Student/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students.AsNoTracking()
                .Include(s => s.Batch)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (student == null) return NotFound();

            return View(student);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student != null)
            {
                _context.Students.Remove(student);
                Log("Deleted student", student.FullName);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Student deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------

        private async Task Validate(Student s, int? ignoreId)
        {
            s.FullName = (s.FullName ?? "").Trim();

            if (!StudentOptions.Statuses.Contains(s.Status))
                ModelState.AddModelError(nameof(s.Status), "Choose a valid status.");

            if (!StudentOptions.Stages.Contains(s.Stage))
                ModelState.AddModelError(nameof(s.Stage), "Choose a valid stage.");

            if (!string.IsNullOrEmpty(s.Gender) && !StudentOptions.Genders.Contains(s.Gender))
                ModelState.AddModelError(nameof(s.Gender), "Choose a valid gender.");

            if (s.BatchId.HasValue)
            {
                var batch = await _context.Batches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == s.BatchId.Value);

                if (batch == null)
                {
                    ModelState.AddModelError(nameof(s.BatchId), "Choose a valid batch.");
                }
                else if (batch.Capacity > 0 && s.Stage == StudentOptions.Present)
                {
                    var other = ignoreId ?? 0;
                    var present = await _context.Students.CountAsync(x =>
                        x.BatchId == batch.Id && x.Stage == StudentOptions.Present && x.Id != other);

                    if (present >= batch.Capacity)
                        ModelState.AddModelError(nameof(s.BatchId), $"This batch is full (capacity {batch.Capacity}).");
                }
            }

            // a student who left needs a leaving date; others have none
            if (s.Stage == StudentOptions.Leave)
            {
                s.LeftOn ??= DateOnly.FromDateTime(DateTime.Today);
            }
            else
            {
                s.LeftOn = null;
                s.LeaveReason = null;
            }
        }

        private async Task LoadBatches(int? selectedId)
        {
            var batches = await _context.Batches.AsNoTracking().OrderBy(b => b.Name).ToListAsync();
            ViewBag.Batches = new SelectList(batches, "Id", "Name", selectedId);
        }

        // Same Activity log as the Course List
        private void Log(string action, string item)
        {
            _context.CourseActivities.Add(new CourseActivity
            {
                At = DateTime.UtcNow,
                UserName = User.Identity?.Name ?? "Unknown",
                Action = action,
                Item = item.Length <= 300 ? item : item[..300]
            });
        }
    }
}