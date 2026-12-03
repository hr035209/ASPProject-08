

using System.Globalization;
using System.Security.Claims;
using ASPProject.Models;
using ASPProject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    public class CourseController : Controller
    {
        private const string DocxType =
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        private static readonly string[] AdminViews = { "addcourse", "addcategory", "deletecategory", "log", "bin" };
        private static readonly string[] AllViews =
            { "courses", "overview", "stats", "report", "saved", "addcourse", "addcategory", "deletecategory", "log", "bin" };
        private static readonly int[] PageSizes = { 10, 25, 50 };
        private static readonly string[] SortKeys = { "name", "newest", "duration", "fee" };
        private static readonly string[] TabKeys = { "all", "active", "inactive", "paused", "draft", "present", "past", "future" };
        private static readonly string[] DurationKeys = { "any", "short", "medium", "long" };
        private static readonly string[] LogKeys = { "all", "added", "edited", "moved", "deleted", "restored" };

        private readonly MyDBContest _db;

        public CourseController(MyDBContest db)
        {
            _db = db;
        }

        private bool IsAdmin => User.IsInRole("Admin");

        private int? CurrentUserId =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        // ================= Everyone: view =================

        public async Task<IActionResult> Index(
            string? view, int? categoryId, string? q,
            string? sort, string? tab, string? duration,
            int page = 1, int pageSize = 10,
            string? logAction = null, int logDays = 7)
        {
            view = view?.ToLowerInvariant();
            if (view == null || !AllViews.Contains(view))
                view = categoryId.HasValue ? "courses" : "overview";

            if (AdminViews.Contains(view) && !IsAdmin) return Forbid();
            if (view == "saved" && CurrentUserId == null) return Challenge();

            var categories = await LoadCategories();
            var selected = categories.FirstOrDefault(c => c.Id == categoryId);

            if (view == "courses")
            {
                selected ??= categories.FirstOrDefault();
                if (selected == null) view = "overview";   // no categories yet
            }

            // the Inactive and Draft tabs are for the Admin only
            var tabKey = Pick(tab, TabKeys, "all");
            if (!IsAdmin && (tabKey == "inactive" || tabKey == "draft")) tabKey = "all";

            var vm = new CourseIndexViewModel
            {
                View = view,
                Categories = categories,
                Selected = selected,
                Search = q,
                TotalCourses = categories.Sum(c => c.CourseCount),
                Sort = Pick(sort, SortKeys, "name"),
                Tab = tabKey,
                DurationFilter = Pick(duration, DurationKeys, "any"),
                PageSize = PageSizes.Contains(pageSize) ? pageSize : 10,
                Page = Math.Max(1, page),
                LogAction = Pick(logAction, LogKeys, "all"),
                LogDays = logDays == 30 ? 30 : logDays == 0 ? 0 : 7
            };

            // ----- courses of the selected category -----
            if (selected != null && (view == "courses" || view == "overview" || view == "stats" || view == "report"))
            {
                var query = VisibleCourses().Where(c => c.CategoryId == selected.Id);

                if (view == "courses")
                {
                    var today = DateOnly.FromDateTime(DateTime.Today);

                    // tab, search, duration and sort run in memory, because the stage comes from the dates
                    var all = await query.ToListAsync();
                    vm.TabCounts = TabKeys.ToDictionary(k => k, k => all.Count(c => InTab(c, k, today)));

                    IEnumerable<Course> found = all.Where(c => InTab(c, vm.Tab, today));

                    if (!string.IsNullOrWhiteSpace(q))
                    {
                        var term = q.Trim();
                        found = found.Where(c => c.Title.Contains(term, StringComparison.OrdinalIgnoreCase));
                    }

                    var list = found
                        .Where(c => InBucket(CourseUi.Months(c.Duration), vm.DurationFilter))
                        .ToList();

                    list = Sorted(list, vm.Sort);

                    vm.TotalFiltered = list.Count;
                    vm.Page = Math.Min(vm.Page, vm.TotalPages);
                    vm.Courses = list.Skip((vm.Page - 1) * vm.PageSize).Take(vm.PageSize).ToList();
                }
                else
                {
                    vm.Courses = await query.OrderBy(c => c.Title).ToListAsync();
                }
            }

            // ----- which of the shown courses the user saved -----
            if (view == "courses" && CurrentUserId is int uid && vm.Courses.Count > 0)
            {
                var ids = vm.Courses.Select(c => c.Id).ToList();
                vm.SavedIds = (await _db.SavedCourses
                    .Where(s => s.UserId == uid && ids.Contains(s.CourseId))
                    .Select(s => s.CourseId)
                    .ToListAsync()).ToHashSet();
            }

            // ----- Saved courses -----
            if (view == "saved" && CurrentUserId is int sid)
            {
                var savedIds = await _db.SavedCourses
                    .Where(s => s.UserId == sid)
                    .OrderByDescending(s => s.SavedAt)
                    .Select(s => s.CourseId)
                    .ToListAsync();

                var found = await VisibleCourses()
                    .Include(c => c.Category)
                    .Where(c => savedIds.Contains(c.Id))
                    .ToListAsync();

                vm.SavedCourses = savedIds
                    .Select(i => found.FirstOrDefault(c => c.Id == i))
                    .Where(c => c != null)
                    .Select(c => c!)
                    .ToList();
                vm.SavedIds = savedIds.ToHashSet();
            }

            // ----- Activity log -----
            if (view == "log")
            {
                vm.Activities = await QueryLog(vm.LogAction, vm.LogDays)
                    .Take(300)
                    .ToListAsync();
            }

            // ----- Recycle bin -----
            if (view == "bin")
            {
                await PurgeBin();

                vm.BinCourses = await _db.Courses.IgnoreQueryFilters().AsNoTracking()
                    .Include(c => c.Category)
                    .Where(c => c.IsDeleted)
                    .OrderByDescending(c => c.DeletedAt)
                    .ToListAsync();

                vm.BinCategories = await _db.CourseCategories.IgnoreQueryFilters().AsNoTracking()
                    .Where(c => c.IsDeleted)
                    .OrderByDescending(c => c.DeletedAt)
                    .ToListAsync();
            }

            return View(vm);
        }

        public async Task<IActionResult> Details(int id)
        {
            var course = await VisibleCourses()
                .Include(c => c.Category)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();

            ViewBag.IsSaved = CurrentUserId is int uid
                && await _db.SavedCourses.AnyAsync(s => s.UserId == uid && s.CourseId == id);

            await LoadCategoryList(course.CategoryId);
            return View(course);
        }

        // ================= Saved (star) =================

        [Authorize]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSave(int id, string? returnUrl)
        {
            if (CurrentUserId is not int uid) return Challenge();
            if (!await VisibleCourses().AnyAsync(c => c.Id == id)) return NotFound();

            var saved = await _db.SavedCourses.FirstOrDefaultAsync(s => s.UserId == uid && s.CourseId == id);
            if (saved == null)
                _db.SavedCourses.Add(new SavedCourse { UserId = uid, CourseId = id });
            else
                _db.SavedCourses.Remove(saved);

            await _db.SaveChangesAsync();
            return BackTo(returnUrl, nameof(Details), new { id });
        }

        // ================= Downloads =================

        public async Task<IActionResult> DownloadCoursePdf(int id)
        {
            var course = await FindCourse(id);
            if (course == null) return NotFound();
            return File(PdfExporter.ForCourse(course), "application/pdf", FileName(course.Title, "pdf"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadCourseWord(int id)
        {
            var course = await FindCourse(id);
            if (course == null) return NotFound();
            return File(WordExporter.ForCourse(course), DocxType, FileName(course.Title, "docx"));
        }

        public async Task<IActionResult> DownloadReportPdf(int? categoryId)
        {
            var data = await BuildReport(categoryId);
            if (data == null) return NotFound();
            return File(PdfExporter.ForReport(data), "application/pdf", FileName(data.Title, "pdf"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadReportWord(int? categoryId)
        {
            var data = await BuildReport(categoryId);
            if (data == null) return NotFound();
            return File(WordExporter.ForReport(data), DocxType, FileName(data.Title, "docx"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExportLog(string? logAction, int logDays = 7)
        {
            var action = Pick(logAction, LogKeys, "all");
            var items = await QueryLog(action, logDays).Take(5000).ToListAsync();

            var rows = new List<string[]> { new[] { "When (UTC)", "User", "Action", "Item" } };
            rows.AddRange(items.Select(a => new[]
            {
                a.At.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), a.UserName, a.Action, a.Item
            }));

            return File(CourseCsv.Build(rows), "text/csv", "activity-log.csv");
        }

        // ================= Admin: categories =================

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(string? name)
        {
            name = name?.Trim();

            if (string.IsNullOrEmpty(name))
            {
                TempData["Error"] = "Enter a category name.";
                return RedirectToAction(nameof(Index), new { view = "addcategory" });
            }

            if (await _db.CourseCategories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
            {
                TempData["Error"] = "That category already exists.";
                return RedirectToAction(nameof(Index), new { view = "addcategory" });
            }

            var category = new CourseCategory { Name = name };
            _db.CourseCategories.Add(category);
            Log("Added category", name);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Category added.";
            return RedirectToAction(nameof(Index), new { view = "courses", categoryId = category.Id });
        }

        // Courses of the deleted category move to the category chosen by the Admin.
        // The category goes to the Recycle bin.
        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id, int? moveToCategoryId)
        {
            var category = await _db.CourseCategories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            var courseCount = await _db.Courses.CountAsync(c => c.CategoryId == id);

            await using var tx = await _db.Database.BeginTransactionAsync();

            if (courseCount > 0)
            {
                var valid = moveToCategoryId.HasValue
                    && moveToCategoryId.Value != id
                    && await _db.CourseCategories.AnyAsync(c => c.Id == moveToCategoryId.Value);

                if (!valid)
                {
                    TempData["Error"] = "Choose another category to move the courses to.";
                    return RedirectToAction(nameof(Index), new { view = "deletecategory", categoryId = id });
                }

                var target = moveToCategoryId!.Value;
                await _db.Courses
                    .Where(c => c.CategoryId == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.CategoryId, target));
            }

            category.IsDeleted = true;
            category.DeletedAt = DateTime.UtcNow;
            Log("Deleted category", courseCount > 0 ? $"{category.Name} ({courseCount} courses moved)" : category.Name);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = courseCount > 0
                ? "Category moved to the Recycle bin and its courses were moved."
                : "Category moved to the Recycle bin.";
            return RedirectToAction(nameof(Index), new { view = "overview" });
        }

        // ================= Admin: courses =================

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(
            [Bind("Title,Duration,Fee,Description,Syllabus,CategoryId,Status,Level,StartDate,EndDate")] Course course)
        {
            await ValidateCourse(course);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = FirstError();
                return RedirectToAction(nameof(Index), new { view = "addcourse", categoryId = course.CategoryId });
            }

            course.UpdatedBy = User.Identity?.Name;
            _db.Courses.Add(course);
            Log("Added course", course.Title);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course added.";
            return RedirectToAction(nameof(Index), new { view = "courses", categoryId = course.CategoryId });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditCourse(int id)
        {
            var course = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();

            await LoadCategoryList(course.CategoryId);
            return View(course);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(
            int id,
            [Bind("Id,Title,Duration,Fee,Description,Syllabus,CategoryId,Status,Level,StartDate,EndDate")] Course course)
        {
            if (id != course.Id) return NotFound();

            await ValidateCourse(course);

            if (!ModelState.IsValid)
            {
                await LoadCategoryList(course.CategoryId);
                return View(course);
            }

            var existing = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (existing == null) return NotFound();

            existing.Title = course.Title;
            existing.Duration = course.Duration;
            existing.Fee = course.Fee;
            existing.Description = course.Description;
            existing.Syllabus = course.Syllabus;
            existing.CategoryId = course.CategoryId;
            existing.Status = course.Status;
            existing.Level = course.Level;
            existing.StartDate = course.StartDate;
            existing.EndDate = course.EndDate;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = User.Identity?.Name;

            Log("Edited course", existing.Title);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Moves the course to the Recycle bin
        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();

            course.IsDeleted = true;
            course.DeletedAt = DateTime.UtcNow;
            Log("Deleted course", course.Title);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course moved to the Recycle bin.";
            return RedirectToAction(nameof(Index), new { view = "courses", categoryId = course.CategoryId });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DuplicateCourse(int id)
        {
            var source = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (source == null) return NotFound();

            var title = source.Title + " (Copy)";
            var copy = new Course
            {
                Title = title.Length <= 150 ? title : title[..150],
                Duration = source.Duration,
                Fee = source.Fee,
                Description = source.Description,
                Syllabus = source.Syllabus,
                Level = source.Level,
                StartDate = source.StartDate,
                EndDate = source.EndDate,
                Status = CourseOptions.Draft,
                CategoryId = source.CategoryId,
                UpdatedBy = User.Identity?.Name
            };

            _db.Courses.Add(copy);
            Log("Duplicated course", source.Title);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course duplicated as a Draft. Edit it and set the status to Active when it is ready.";
            return RedirectToAction(nameof(EditCourse), new { id = copy.Id });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveCourse(int id, int categoryId, string? returnUrl)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id);
            var target = await _db.CourseCategories.FirstOrDefaultAsync(c => c.Id == categoryId);
            if (course == null || target == null) return NotFound();

            course.CategoryId = target.Id;
            course.UpdatedAt = DateTime.UtcNow;
            course.UpdatedBy = User.Identity?.Name;
            Log("Moved course", $"{course.Title} to {target.Name}");
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Course moved to {target.Name}.";
            return BackTo(returnUrl, nameof(Index), new { view = "courses", categoryId = target.Id });
        }

        // Several courses at once: move, delete (Recycle bin) or export to CSV
        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Bulk(string? op, int[]? ids, int? moveToCategoryId, int categoryId, string? returnUrl)
        {
            var back = new { view = "courses", categoryId };

            if (ids == null || ids.Length == 0)
            {
                TempData["Error"] = "Select at least one course.";
                return BackTo(returnUrl, nameof(Index), back);
            }

            var courses = await _db.Courses
                .Include(c => c.Category)
                .Where(c => ids.Contains(c.Id))
                .ToListAsync();

            if (courses.Count == 0) return BackTo(returnUrl, nameof(Index), back);

            switch (op)
            {
                case "export":
                    {
                        var rows = new List<string[]>
                        {
                            new[] { "Title", "Category", "Duration", "Fee", "Level", "Status", "Start date", "End date" }
                        };
                        rows.AddRange(courses.OrderBy(c => c.Title).Select(c => new[]
                        {
                            c.Title,
                            c.Category?.Name ?? "",
                            c.Duration ?? "",
                            c.Fee?.ToString("0.##", CultureInfo.InvariantCulture) ?? "",
                            c.Level,
                            c.Status,
                            c.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                            c.EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? ""
                        }));
                        return File(CourseCsv.Build(rows), "text/csv", "courses.csv");
                    }

                case "move":
                    {
                        var target = moveToCategoryId.HasValue
                            ? await _db.CourseCategories.FirstOrDefaultAsync(c => c.Id == moveToCategoryId.Value)
                            : null;

                        if (target == null)
                        {
                            TempData["Error"] = "Choose a category to move the courses to.";
                            return BackTo(returnUrl, nameof(Index), back);
                        }

                        foreach (var c in courses)
                        {
                            c.CategoryId = target.Id;
                            c.UpdatedAt = DateTime.UtcNow;
                            c.UpdatedBy = User.Identity?.Name;
                        }

                        Log("Moved courses", $"{courses.Count} courses to {target.Name}");
                        await _db.SaveChangesAsync();

                        TempData["Success"] = $"{courses.Count} course(s) moved to {target.Name}.";
                        return BackTo(returnUrl, nameof(Index), back);
                    }

                case "delete":
                    {
                        foreach (var c in courses)
                        {
                            c.IsDeleted = true;
                            c.DeletedAt = DateTime.UtcNow;
                        }

                        Log("Deleted courses", $"{courses.Count} courses");
                        await _db.SaveChangesAsync();

                        TempData["Success"] = $"{courses.Count} course(s) moved to the Recycle bin.";
                        return BackTo(returnUrl, nameof(Index), back);
                    }

                default:
                    TempData["Error"] = "Choose an action.";
                    return BackTo(returnUrl, nameof(Index), back);
            }
        }

        // ================= Admin: Recycle bin =================

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreCourse(int id)
        {
            var course = await _db.Courses.IgnoreQueryFilters()
                .Include(c => c.Category)
                .FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted);
            if (course == null) return NotFound();

            if (course.Category == null || course.Category.IsDeleted)
            {
                TempData["Error"] = $"Restore the category \"{course.Category?.Name}\" first, then restore this course.";
                return RedirectToAction(nameof(Index), new { view = "bin" });
            }

            course.IsDeleted = false;
            course.DeletedAt = null;
            Log("Restored course", course.Title);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course restored.";
            return RedirectToAction(nameof(Index), new { view = "bin" });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreCategory(int id)
        {
            var category = await _db.CourseCategories.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted);
            if (category == null) return NotFound();

            if (await _db.CourseCategories.AnyAsync(c => c.Name.ToLower() == category.Name.ToLower()))
            {
                TempData["Error"] = $"A category named \"{category.Name}\" already exists. Rename or delete it first.";
                return RedirectToAction(nameof(Index), new { view = "bin" });
            }

            category.IsDeleted = false;
            category.DeletedAt = null;
            Log("Restored category", category.Name);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Category restored.";
            return RedirectToAction(nameof(Index), new { view = "bin" });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourseForever(int id)
        {
            var course = await _db.Courses.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted);
            if (course == null) return NotFound();

            Log("Deleted course forever", course.Title);
            await _db.SaveChangesAsync();
            await DeleteCoursesForever(new List<int> { id });

            TempData["Success"] = "Course deleted forever.";
            return RedirectToAction(nameof(Index), new { view = "bin" });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategoryForever(int id)
        {
            var category = await _db.CourseCategories.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted);
            if (category == null) return NotFound();

            if (await _db.Courses.IgnoreQueryFilters().AnyAsync(c => c.CategoryId == id))
            {
                TempData["Error"] = "This category still has courses in the Recycle bin. Delete those courses forever first.";
                return RedirectToAction(nameof(Index), new { view = "bin" });
            }

            Log("Deleted category forever", category.Name);
            await _db.SaveChangesAsync();
            await _db.CourseCategories.IgnoreQueryFilters().Where(c => c.Id == id).ExecuteDeleteAsync();

            TempData["Success"] = "Category deleted forever.";
            return RedirectToAction(nameof(Index), new { view = "bin" });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyBin()
        {
            var courseIds = await _db.Courses.IgnoreQueryFilters()
                .Where(c => c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();
            await DeleteCoursesForever(courseIds);

            var used = await _db.Courses.IgnoreQueryFilters().Select(c => c.CategoryId).Distinct().ToListAsync();
            await _db.CourseCategories.IgnoreQueryFilters()
                .Where(c => c.IsDeleted && !used.Contains(c.Id))
                .ExecuteDeleteAsync();

            Log("Deleted forever", "Emptied the Recycle bin");
            await _db.SaveChangesAsync();

            TempData["Success"] = "Recycle bin emptied.";
            return RedirectToAction(nameof(Index), new { view = "bin" });
        }

        // ================= helpers =================

        // Viewers see Active and Paused courses. Admin sees Inactive and Draft courses too.
        private IQueryable<Course> VisibleCourses()
        {
            var query = _db.Courses.AsNoTracking();
            if (!IsAdmin)
                query = query.Where(c => c.Status == CourseOptions.Active || c.Status == CourseOptions.Paused);
            return query;
        }

        private async Task<List<CategoryItem>> LoadCategories()
        {
            var admin = IsAdmin;

            var rows = await _db.CourseCategories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    Count = c.Courses.Count(x => admin
                        || x.Status == CourseOptions.Active
                        || x.Status == CourseOptions.Paused)
                })
                .ToListAsync();

            return rows.Select((r, i) => new CategoryItem
            {
                Id = r.Id,
                Name = r.Name,
                CourseCount = r.Count,
                Color = CourseUi.Color(i),
                Code = CourseUi.Code(r.Name)
            }).ToList();
        }

        private Task<Course?> FindCourse(int id) =>
            VisibleCourses().Include(c => c.Category).FirstOrDefaultAsync(c => c.Id == id);

        private async Task LoadCategoryList(int? selectedId)
        {
            var categories = await _db.CourseCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedId);
        }

        private async Task ValidateCourse(Course course)
        {
            if (!await _db.CourseCategories.AnyAsync(c => c.Id == course.CategoryId))
                ModelState.AddModelError(nameof(course.CategoryId), "Choose a category.");

            if (!CourseOptions.Statuses.Contains(course.Status))
                ModelState.AddModelError(nameof(course.Status), "Choose a valid status.");

            if (!CourseOptions.Levels.Contains(course.Level))
                ModelState.AddModelError(nameof(course.Level), "Choose a valid level.");

            if (course.StartDate.HasValue && course.EndDate.HasValue && course.EndDate < course.StartDate)
                ModelState.AddModelError(nameof(course.EndDate), "The end date cannot be before the start date.");
        }

        private string FirstError() =>
            ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrEmpty(m)) ?? "Check the form and try again.";

        // Adds one line to the Activity log (saved with the next SaveChanges)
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

        private IQueryable<CourseActivity> QueryLog(string action, int days)
        {
            var from = DateTime.UtcNow.AddDays(days <= 0 ? -36500 : -days);
            var query = _db.CourseActivities.AsNoTracking().Where(a => a.At >= from);

            if (action != "all")
            {
                var prefix = char.ToUpperInvariant(action[0]) + action[1..] + "%";   // "Added%"
                query = query.Where(a => EF.Functions.ILike(a.Action, prefix));
            }

            return query.OrderByDescending(a => a.At);
        }

        private async Task DeleteCoursesForever(List<int> ids)
        {
            if (ids.Count == 0) return;

            await _db.SavedCourses.Where(s => ids.Contains(s.CourseId)).ExecuteDeleteAsync();
            await _db.TeacherCourses.Where(t => ids.Contains(t.CourseId)).ExecuteDeleteAsync();
            await _db.ClassSlots.Where(s => ids.Contains(s.CourseId)).ExecuteDeleteAsync();
            await _db.TeacherReviews.Where(r => ids.Contains(r.CourseId)).ExecuteDeleteAsync();
            await _db.Courses.IgnoreQueryFilters().Where(c => ids.Contains(c.Id)).ExecuteDeleteAsync();
        }

        // Items stay in the Recycle bin for CourseOptions.BinDays days
        private async Task PurgeBin()
        {
            var cutoff = DateTime.UtcNow.AddDays(-CourseOptions.BinDays);

            var oldCourseIds = await _db.Courses.IgnoreQueryFilters()
                .Where(c => c.IsDeleted && c.DeletedAt < cutoff)
                .Select(c => c.Id)
                .ToListAsync();
            await DeleteCoursesForever(oldCourseIds);

            var used = await _db.Courses.IgnoreQueryFilters().Select(c => c.CategoryId).Distinct().ToListAsync();
            await _db.CourseCategories.IgnoreQueryFilters()
                .Where(c => c.IsDeleted && c.DeletedAt < cutoff && !used.Contains(c.Id))
                .ExecuteDeleteAsync();
        }

        private async Task<ReportData?> BuildReport(int? categoryId)
        {
            if (categoryId.HasValue)
            {
                var cat = await _db.CourseCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId.Value);
                if (cat == null) return null;

                var courses = await VisibleCourses()
                    .Where(c => c.CategoryId == cat.Id)
                    .OrderBy(c => c.Title)
                    .ToListAsync();

                return new ReportData
                {
                    Title = $"Course report: {cat.Name}",
                    Header = new[] { "Course", "Duration", "Fee" },
                    Rows = courses.Select(c => new[]
                    {
                        c.Title,
                        c.Duration ?? "-",
                        c.Fee?.ToString("N2", CultureInfo.InvariantCulture) ?? "-"
                    }).ToList(),
                    Footer = new[] { "Total", $"{courses.Count} courses", "" }
                };
            }

            var cats = await LoadCategories();
            var total = cats.Sum(c => c.CourseCount);

            return new ReportData
            {
                Title = "Course report: all categories",
                Header = new[] { "Category", "Courses", "Share" },
                Rows = cats.Select(c => new[]
                {
                    c.Name,
                    c.CourseCount.ToString(),
                    total == 0 ? "0%" : $"{Math.Round(100.0 * c.CourseCount / total)}%"
                }).ToList(),
                Footer = new[] { "Total", total.ToString(), "" }
            };
        }

        private static string Pick(string? value, string[] allowed, string fallback)
        {
            var v = value?.ToLowerInvariant();
            return v != null && allowed.Contains(v) ? v : fallback;
        }

        // The tab a course belongs to: its status, or the stage from its dates
        private static bool InTab(Course c, string tab, DateOnly today) => tab switch
        {
            "active" => c.Status == CourseOptions.Active,
            "inactive" => c.Status == CourseOptions.Inactive,
            "paused" => c.Status == CourseOptions.Paused,
            "draft" => c.Status == CourseOptions.Draft,
            "present" => CourseOptions.Stage(c.StartDate, c.EndDate, today) == CourseOptions.Present,
            "past" => CourseOptions.Stage(c.StartDate, c.EndDate, today) == CourseOptions.Past,
            "future" => CourseOptions.Stage(c.StartDate, c.EndDate, today) == CourseOptions.Future,
            _ => true
        };

        // short = up to 3 months, medium = 4 to 6 months, long = more than 6 months
        private static bool InBucket(int months, string bucket) => bucket switch
        {
            "short" => months > 0 && months <= 3,
            "medium" => months >= 4 && months <= 6,
            "long" => months > 6,
            _ => true
        };

        private static List<Course> Sorted(List<Course> list, string sort) => sort switch
        {
            "newest" => list.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Title).ToList(),
            "duration" => list.OrderBy(c => CourseUi.Months(c.Duration)).ThenBy(c => c.Title).ToList(),
            "fee" => list.OrderBy(c => c.Fee ?? decimal.MaxValue).ThenBy(c => c.Title).ToList(),
            _ => list.OrderBy(c => c.Title).ToList()
        };

        // Goes back to a local address, else to the given action
        private IActionResult BackTo(string? returnUrl, string action, object? routeValues = null) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(action, routeValues);

        private static string FileName(string title, string ext)
        {
            var bad = Path.GetInvalidFileNameChars();
            var clean = new string(title.Select(ch => bad.Contains(ch) ? '-' : ch).ToArray()).Trim();
            return (clean.Length == 0 ? "course" : clean) + "." + ext;
        }
    }
}