


using System.Globalization;
using System.Security.Claims;
using ASPProject.Models;
using ASPProject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    public class TeacherController : Controller
    {
        private const string DocxType =
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        private static readonly string[] InsightViews = { "stats", "workload", "ratings", "report" };

        private readonly MyDBContest _db;

        public TeacherController(MyDBContest db)
        {
            _db = db;
        }

        private bool IsAdmin => User.IsInRole("Admin");

        private int? CurrentUserId =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        // ================= Everyone: view =================

        // Courses of a category, or Statistics / Workload / Ratings / Report for a scope
        public async Task<IActionResult> Index(int? categoryId, string? q, string? level, string? view)
        {
            view = view?.ToLowerInvariant();
            if (view == null || !InsightViews.Contains(view)) view = "courses";

            var categories = await LoadCategories();

            // courses view: one category is always open. Other views: no category = all categories.
            var selected = categories.FirstOrDefault(c => c.Id == categoryId);
            if (view == "courses") selected ??= categories.FirstOrDefault();

            var levelName = CourseOptions.Levels.FirstOrDefault(l => l.Equals(level, StringComparison.OrdinalIgnoreCase));

            var vm = new TeacherIndexViewModel
            {
                View = view,
                Categories = categories,
                Selected = selected,
                Search = q,
                Level = levelName ?? "all"
            };

            var visible = VisibleTeachers();
            vm.TeacherCount = await visible.CountAsync();
            vm.ActiveCount = await visible.CountAsync(t => t.Status == TeacherOptions.Active);
            vm.OnLeaveCount = await visible.CountAsync(t => t.Status == "On leave");

            if (view != "courses")
            {
                vm.Insights = await LoadInsights(selected?.Id, null);
                if (vm.Insights == null) return NotFound();
                return View(vm);
            }

            if (selected != null)
            {
                var query = VisibleCourses().Where(c => c.CategoryId == selected.Id);

                if (!string.IsNullOrWhiteSpace(q))
                {
                    var term = "%" + q.Trim() + "%";
                    query = query.Where(c => EF.Functions.ILike(c.Title, term));
                }

                if (levelName != null)
                    query = query.Where(c => c.Level == levelName);

                var courses = await query.OrderBy(c => c.Title).ToListAsync();

                var courseIds = courses.Select(c => c.Id).ToList();
                var links = await _db.TeacherCourses.AsNoTracking()
                    .Where(l => courseIds.Contains(l.CourseId))
                    .ToListAsync();

                var teacherIds = links.Select(l => l.TeacherId).Distinct().ToList();
                var teachers = await VisibleTeachers()
                    .Where(t => teacherIds.Contains(t.Id))
                    .OrderBy(t => t.FullName)
                    .ToListAsync();

                vm.Courses = courses.Select(c => new CourseTeachers
                {
                    Course = c,
                    Teachers = teachers
                        .Where(t => links.Any(l => l.CourseId == c.Id && l.TeacherId == t.Id))
                        .ToList()
                }).ToList();
            }

            return View(vm);
        }

        // The inside page of one course
        public async Task<IActionResult> OpenCourse(int id, int? teacherId, string? view, int? highlight)
        {
            var course = await VisibleCourses().Include(c => c.Category).FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();

            view = view?.ToLowerInvariant();
            if ((view == "addexisting" || view == "leave") && !IsAdmin) return Forbid();

            var admin = IsAdmin;

            var linkedIds = await _db.TeacherCourses.AsNoTracking()
                .Where(l => l.CourseId == id)
                .Select(l => l.TeacherId)
                .ToListAsync();

            var teachers = await VisibleTeachers()
                .Where(t => linkedIds.Contains(t.Id))
                .OrderBy(t => t.FullName)
                .ToListAsync();

            var teacherIds = teachers.Select(t => t.Id).ToList();

            var categories = await LoadCategories();
            var index = categories.FindIndex(c => c.Id == course.CategoryId);
            var today = DateOnly.FromDateTime(DateTime.Now);

            var vm = new CourseTeachersViewModel
            {
                Course = course,
                CategoryName = course.Category?.Name ?? "",
                Color = CourseUi.Color(Math.Max(0, index)),
                Teachers = teachers,
                HighlightId = highlight,
                ActiveCount = teachers.Count(t => t.Status == TeacherOptions.Active),
                OnLeaveCount = teachers.Count(t => t.Status == "On leave"),
                AverageExperience = teachers.Count == 0 ? 0 : Math.Round(teachers.Average(t => t.ExperienceYears), 1)
            };

            // teachers on an approved leave today
            vm.OnLeaveUntil = (await _db.TeacherLeaves.AsNoTracking()
                    .Where(l => teacherIds.Contains(l.TeacherId)
                                && l.Status == "Approved"
                                && l.FromDate <= today
                                && l.ToDate >= today)
                    .ToListAsync())
                .GroupBy(l => l.TeacherId)
                .ToDictionary(g => g.Key, g => g.Max(l => l.ToDate));

            if (teacherId.HasValue)
            {
                vm.Selected = teachers.FirstOrDefault(t => t.Id == teacherId.Value);
                if (vm.Selected == null) return NotFound();

                vm.View = "teacher";
                vm.SelectedCourses = await CoursesOf(vm.Selected.Id);

                vm.SelectedSlots = await _db.ClassSlots.AsNoTracking()
                    .Where(s => s.TeacherId == vm.Selected.Id)
                    .OrderBy(s => s.Start)
                    .ToListAsync();
                vm.CourseTitles = await TitlesOf(vm.SelectedSlots.Select(s => s.CourseId));

                vm.Reviews = await _db.TeacherReviews.AsNoTracking()
                    .Where(r => r.TeacherId == vm.Selected.Id && r.CourseId == id)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();

                if (User.IsInRole("Student") && CurrentUserId is int uid)
                {
                    vm.CanReview = true;
                    vm.MyReview = vm.Reviews.FirstOrDefault(r => r.UserId == uid);
                }

                if (admin)
                {
                    vm.SelectedLeaves = await _db.TeacherLeaves.AsNoTracking()
                        .Include(l => l.Substitute)
                        .Where(l => l.TeacherId == vm.Selected.Id)
                        .OrderByDescending(l => l.FromDate)
                        .ToListAsync();
                }
            }
            else if (view == "schedule")
            {
                vm.View = "schedule";
                vm.CourseSlots = await _db.ClassSlots.AsNoTracking()
                    .Include(s => s.Teacher)
                    .Where(s => s.CourseId == id && teacherIds.Contains(s.TeacherId))
                    .OrderBy(s => s.Start)
                    .ToListAsync();
            }
            else if (view != null && InsightViews.Contains(view))
            {
                vm.View = view;
                vm.Insights = await LoadInsights(null, id);
            }
            else if (view == "leave")
            {
                vm.View = "leave";

                vm.Leaves = await _db.TeacherLeaves.AsNoTracking()
                    .Include(l => l.Teacher)
                    .Include(l => l.Substitute)
                    .Where(l => teacherIds.Contains(l.TeacherId))
                    .OrderByDescending(l => l.FromDate)
                    .ToListAsync();

                vm.SubstituteChoices = await _db.Teachers.AsNoTracking()
                    .Where(t => t.Status != "Inactive")
                    .OrderBy(t => t.FullName)
                    .ToListAsync();
            }
            else if (view == "addexisting")
            {
                vm.View = "addexisting";
                vm.Available = await _db.Teachers.AsNoTracking()
                    .Where(t => !linkedIds.Contains(t.Id))
                    .OrderBy(t => t.FullName)
                    .ToListAsync();
            }

            return View(vm);
        }

        // Full teacher profile. Read only, only an Admin can change it.
        public async Task<IActionResult> Details(int id)
        {
            var teacher = await VisibleTeachers().FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            return View(new TeacherDetailsViewModel
            {
                Teacher = teacher,
                Courses = await CoursesOf(id)
            });
        }

        // ================= Downloads =================

        public async Task<IActionResult> DownloadPdf(int id)
        {
            var teacher = await VisibleTeachers().FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            var titles = (await CoursesOf(id)).Select(c => c.Title).ToList();
            var showContact = User.Identity?.IsAuthenticated == true;

            return File(PdfExporter.ForTeacher(teacher, titles, showContact), "application/pdf", FileName(teacher.FullName, "pdf"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadWord(int id)
        {
            var teacher = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            var titles = (await CoursesOf(id)).Select(c => c.Title).ToList();
            return File(WordExporter.ForTeacher(teacher, titles), DocxType, FileName(teacher.FullName, "docx"));
        }

        public async Task<IActionResult> DownloadReportPdf(int? categoryId, int? courseId)
        {
            var insights = await LoadInsights(categoryId, courseId);
            if (insights == null) return NotFound();

            var data = BuildReport(insights);
            return File(PdfExporter.ForReport(data), "application/pdf", FileName(data.Title, "pdf"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadReportWord(int? categoryId, int? courseId)
        {
            var insights = await LoadInsights(categoryId, courseId);
            if (insights == null) return NotFound();

            var data = BuildReport(insights);
            return File(WordExporter.ForReport(data), DocxType, FileName(data.Title, "docx"));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadReportCsv(int? categoryId, int? courseId)
        {
            var insights = await LoadInsights(categoryId, courseId);
            if (insights == null) return NotFound();

            var data = BuildReport(insights);
            var rows = new List<string[]> { data.Header };
            rows.AddRange(data.Rows);
            if (data.Footer != null) rows.Add(data.Footer);

            return File(CourseCsv.Build(rows), "text/csv", FileName(data.Title, "csv"));
        }

        // ================= Reviews =================

        // Only a Student can rate. One review per teacher and course, a second one replaces the first.
        [Authorize(Roles = "Student")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveReview(int teacherId, int courseId, int rating, string? comment, bool anonymous)
        {
            if (CurrentUserId is not int uid) return Challenge();

            IActionResult Back() => RedirectToAction(nameof(OpenCourse), new { id = courseId, teacherId });

            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "Choose a rating from 1 to 5.";
                return Back();
            }

            var teacher = await VisibleTeachers().FirstOrDefaultAsync(t => t.Id == teacherId);
            var course = await VisibleCourses().FirstOrDefaultAsync(c => c.Id == courseId);
            if (teacher == null || course == null) return NotFound();

            if (!await _db.TeacherCourses.AnyAsync(l => l.TeacherId == teacherId && l.CourseId == courseId))
                return NotFound();

            var text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (text != null && text.Length > 500) text = text[..500];

            var author = User.Identity?.Name ?? "Student";
            if (author.Length > 100) author = author[..100];

            var existing = await _db.TeacherReviews
                .FirstOrDefaultAsync(r => r.UserId == uid && r.TeacherId == teacherId && r.CourseId == courseId);

            if (existing == null)
            {
                _db.TeacherReviews.Add(new TeacherReview
                {
                    TeacherId = teacherId,
                    CourseId = courseId,
                    UserId = uid,
                    Rating = rating,
                    Comment = text,
                    Anonymous = anonymous,
                    AuthorName = author
                });
            }
            else
            {
                existing.Rating = rating;
                existing.Comment = text;
                existing.Anonymous = anonymous;
                existing.AuthorName = author;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = existing == null ? "Thank you. Your review was saved." : "Your review was updated.";
            return Back();
        }

        // The Admin can delete any review. A student can delete their own.
        [Authorize]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id, int courseId)
        {
            var review = await _db.TeacherReviews.FirstOrDefaultAsync(r => r.Id == id);
            if (review == null) return NotFound();

            if (!IsAdmin && review.UserId != CurrentUserId) return Forbid();

            var teacherId = review.TeacherId;
            _db.TeacherReviews.Remove(review);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Review deleted.";
            return RedirectToAction(nameof(OpenCourse), new { id = courseId, teacherId });
        }

        // ================= Admin: add teacher =================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(int? categoryId, int[]? courseIds)
        {
            var vm = await BuildForm(new TeacherFormViewModel
            {
                CategoryId = categoryId ?? 0,
                CourseIds = courseIds?.ToList() ?? new List<int>()
            });

            if (!vm.Categories.Any() || !vm.Courses.Any())
            {
                TempData["Error"] = "Add a category and a course first. A teacher must belong to at least one course.";
                return RedirectToAction("Index", "Course", new { view = vm.Categories.Any() ? "addcourse" : "addcategory" });
            }

            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FullName,Designation,Email,Phone,ExperienceYears,Status,Bio,Qualifications")] Teacher teacher,
            int categoryId, int[]? courseIds, string? saveAction)
        {
            courseIds = courseIds?.Distinct().ToArray() ?? Array.Empty<int>();

            await ValidateTeacher(teacher, null);
            await ValidateCourses(categoryId, courseIds);

            if (!ModelState.IsValid)
            {
                return View(await BuildForm(new TeacherFormViewModel
                {
                    Teacher = teacher,
                    CategoryId = categoryId,
                    CourseIds = courseIds.ToList()
                }));
            }

            teacher.FullName = teacher.FullName.Trim();
            teacher.UpdatedBy = User.Identity?.Name;
            foreach (var cid in courseIds)
                teacher.Assignments.Add(new TeacherCourse { CourseId = cid });

            _db.Teachers.Add(teacher);
            Log("Added teacher", teacher.FullName);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Teacher added.";

            // "Save and add another" keeps the category and the courses
            if (saveAction == "another")
                return RedirectToAction(nameof(Create), new { categoryId, courseIds });

            // Back to the inside page of the first chosen course, the new teacher highlighted
            return RedirectToAction(nameof(OpenCourse), new { id = courseIds[0], highlight = teacher.Id });
        }

        // ================= Admin: edit, assign, remove, delete =================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, int? courseId)
        {
            var teacher = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            ViewBag.CourseId = courseId;
            return View(teacher);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, int? courseId,
            [Bind("Id,FullName,Designation,Email,Phone,ExperienceYears,Status,Bio,Qualifications")] Teacher teacher)
        {
            if (id != teacher.Id) return NotFound();

            await ValidateTeacher(teacher, id);
            if (!ModelState.IsValid)
            {
                ViewBag.CourseId = courseId;
                return View(teacher);
            }

            var existing = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id);
            if (existing == null) return NotFound();

            existing.FullName = teacher.FullName.Trim();
            existing.Designation = teacher.Designation;
            existing.Email = teacher.Email;
            existing.Phone = teacher.Phone;
            existing.ExperienceYears = teacher.ExperienceYears;
            existing.Status = teacher.Status;
            existing.Bio = teacher.Bio;
            existing.Qualifications = teacher.Qualifications;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = User.Identity?.Name;

            Log("Edited teacher", existing.FullName);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Teacher updated.";

            return courseId.HasValue
                ? RedirectToAction(nameof(OpenCourse), new { id = courseId.Value, teacherId = id })
                : RedirectToAction(nameof(Details), new { id });
        }

        // All the courses of one teacher, in every category
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Assign(int id)
        {
            var teacher = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            var selected = (await _db.TeacherCourses
                .Where(l => l.TeacherId == id)
                .Select(l => l.CourseId)
                .ToListAsync()).ToHashSet();

            return View(await BuildAssign(teacher, selected));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int id, int[]? courseIds)
        {
            var teacher = await _db.Teachers.Include(t => t.Assignments).FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            courseIds = courseIds?.Distinct().ToArray() ?? Array.Empty<int>();
            var shownIds = await _db.Courses.Select(c => c.Id).ToListAsync();   // courses that are not in the Recycle bin

            if (courseIds.Length == 0 || courseIds.Any(c => !shownIds.Contains(c)))
            {
                ModelState.AddModelError("", courseIds.Length == 0
                    ? "Choose at least one course."
                    : "One of the chosen courses no longer exists.");
                return View(await BuildAssign(teacher, courseIds.ToHashSet()));
            }

            // Remove only the courses the Admin could see and un-ticked
            var remove = teacher.Assignments
                .Where(a => shownIds.Contains(a.CourseId) && !courseIds.Contains(a.CourseId))
                .ToList();
            _db.TeacherCourses.RemoveRange(remove);

            var have = teacher.Assignments.Select(a => a.CourseId).ToHashSet();
            foreach (var cid in courseIds.Where(c => !have.Contains(c)))
                teacher.Assignments.Add(new TeacherCourse { CourseId = cid });

            teacher.UpdatedAt = DateTime.UtcNow;
            teacher.UpdatedBy = User.Identity?.Name;
            Log("Assigned teacher", $"{teacher.FullName} ({courseIds.Length} courses)");
            await _db.SaveChangesAsync();

            // the classes and reviews of the courses that were removed go too
            var removedIds = remove.Select(r => r.CourseId).ToList();
            if (removedIds.Count > 0)
            {
                await _db.ClassSlots
                    .Where(s => s.TeacherId == id && removedIds.Contains(s.CourseId))
                    .ExecuteDeleteAsync();
                await _db.TeacherReviews
                    .Where(r => r.TeacherId == id && removedIds.Contains(r.CourseId))
                    .ExecuteDeleteAsync();
            }

            TempData["Success"] = "Courses updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // "Assign existing teacher" on the inside page of a course
        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignExisting(int courseId, int teacherId)
        {
            var course = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == teacherId);
            if (course == null || teacher == null) return NotFound();

            if (!await _db.TeacherCourses.AnyAsync(l => l.TeacherId == teacherId && l.CourseId == courseId))
            {
                _db.TeacherCourses.Add(new TeacherCourse { TeacherId = teacherId, CourseId = courseId });
                teacher.UpdatedAt = DateTime.UtcNow;
                teacher.UpdatedBy = User.Identity?.Name;
                Log("Assigned teacher", $"{teacher.FullName} to {course.Title}");
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = $"{teacher.FullName} now teaches {course.Title}.";
            return RedirectToAction(nameof(OpenCourse), new { id = courseId, highlight = teacherId });
        }

        // Takes a teacher off one course. A teacher must keep at least one course.
        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCourse(int teacherId, int courseId)
        {
            var teacher = await _db.Teachers.Include(t => t.Assignments).FirstOrDefaultAsync(t => t.Id == teacherId);
            if (teacher == null) return NotFound();

            var link = teacher.Assignments.FirstOrDefault(a => a.CourseId == courseId);
            if (link == null) return RedirectToAction(nameof(OpenCourse), new { id = courseId });

            var otherIds = teacher.Assignments.Where(a => a.CourseId != courseId).Select(a => a.CourseId).ToList();
            var remaining = await _db.Courses.CountAsync(c => otherIds.Contains(c.Id));

            if (remaining == 0)
            {
                TempData["Error"] = "A teacher must keep at least one course. Assign another course first, or delete the teacher.";
                return RedirectToAction(nameof(OpenCourse), new { id = courseId, teacherId });
            }

            var title = await _db.Courses.Where(c => c.Id == courseId).Select(c => c.Title).FirstOrDefaultAsync();

            _db.TeacherCourses.Remove(link);
            Log("Removed teacher", $"{teacher.FullName} from {title}");
            await _db.SaveChangesAsync();

            // the classes and reviews of this course go too
            await _db.ClassSlots
                .Where(s => s.TeacherId == teacherId && s.CourseId == courseId)
                .ExecuteDeleteAsync();
            await _db.TeacherReviews
                .Where(r => r.TeacherId == teacherId && r.CourseId == courseId)
                .ExecuteDeleteAsync();

            TempData["Success"] = $"{teacher.FullName} was removed from this course.";
            return RedirectToAction(nameof(OpenCourse), new { id = courseId });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int? courseId)
        {
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id);
            if (teacher == null) return NotFound();

            _db.Teachers.Remove(teacher);   // assignments, classes, leaves and reviews are removed with it
            Log("Deleted teacher", teacher.FullName);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Teacher deleted.";

            return courseId.HasValue
                ? RedirectToAction(nameof(OpenCourse), new { id = courseId.Value })
                : RedirectToAction(nameof(Index));
        }

        // ================= Schedule (Admin changes) =================

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSlot(int courseId, int teacherId, int day, TimeOnly start, TimeOnly end, string? room)
        {
            IActionResult Back() => RedirectToAction(nameof(OpenCourse), new { id = courseId, view = "schedule" });

            if (day < 0 || day > 6)
            {
                TempData["Error"] = "Choose a day.";
                return Back();
            }

            if (end <= start)
            {
                TempData["Error"] = "The end time must be after the start time.";
                return Back();
            }

            var teacher = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teacherId);
            var course = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
            if (teacher == null || course == null) return NotFound();

            if (!await _db.TeacherCourses.AnyAsync(l => l.TeacherId == teacherId && l.CourseId == courseId))
            {
                TempData["Error"] = "This teacher does not teach this course.";
                return Back();
            }

            if (teacher.Status == "Inactive")
            {
                TempData["Error"] = "An inactive teacher cannot get new classes.";
                return Back();
            }

            var clash = await FindSlotClash(teacherId, day, start, end);
            if (clash != null)
            {
                TempData["Error"] = clash;
                return Back();
            }

            var roomText = string.IsNullOrWhiteSpace(room) ? null : room.Trim();
            if (roomText != null && roomText.Length > 50) roomText = roomText[..50];

            _db.ClassSlots.Add(new ClassSlot
            {
                TeacherId = teacherId,
                CourseId = courseId,
                Day = day,
                Start = start,
                End = end,
                Room = roomText
            });

            Log("Added class", $"{teacher.FullName}, {course.Title}, {ScheduleUi.DayName(day)} {ScheduleUi.Time(start)}");
            await _db.SaveChangesAsync();

            TempData["Success"] = "Class added.";
            return Back();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(int id, int courseId)
        {
            var slot = await _db.ClassSlots.Include(s => s.Teacher).FirstOrDefaultAsync(s => s.Id == id);
            if (slot != null)
            {
                _db.ClassSlots.Remove(slot);
                Log("Removed class", $"{slot.Teacher?.FullName}, {ScheduleUi.DayName(slot.Day)} {ScheduleUi.Time(slot.Start)}");
                await _db.SaveChangesAsync();
                TempData["Success"] = "Class removed.";
            }

            return RedirectToAction(nameof(OpenCourse), new { id = courseId, view = "schedule" });
        }

        // ================= Leave and substitutes (Admin) =================

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLeave(
            int courseId, int teacherId, DateOnly fromDate, DateOnly toDate,
            string? reason, string? status, int? substituteId)
        {
            IActionResult Back() => RedirectToAction(nameof(OpenCourse), new { id = courseId, view = "leave" });

            var teacher = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teacherId);
            if (teacher == null) return NotFound();

            if (toDate < fromDate)
            {
                TempData["Error"] = "The last day cannot be before the first day.";
                return Back();
            }

            var finalStatus = status != null && LeaveOptions.Statuses.Contains(status) ? status : "Pending";

            if (await _db.TeacherLeaves.AnyAsync(l => l.TeacherId == teacherId
                                                      && l.Status != "Rejected"
                                                      && l.FromDate <= toDate
                                                      && l.ToDate >= fromDate))
            {
                TempData["Error"] = "This teacher already has a leave in these dates.";
                return Back();
            }

            Teacher? substitute = null;
            if (substituteId.HasValue)
            {
                substitute = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == substituteId.Value);

                var problem = await CheckSubstitute(teacherId, substitute, fromDate, toDate);
                if (problem != null)
                {
                    TempData["Error"] = problem;
                    return Back();
                }
            }

            var reasonText = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            if (reasonText != null && reasonText.Length > 300) reasonText = reasonText[..300];

            _db.TeacherLeaves.Add(new TeacherLeave
            {
                TeacherId = teacherId,
                FromDate = fromDate,
                ToDate = toDate,
                Reason = reasonText,
                Status = finalStatus,
                SubstituteTeacherId = substitute?.Id,
                DecidedBy = finalStatus == "Pending" ? null : User.Identity?.Name
            });

            Log("Added leave", $"{teacher.FullName}, {fromDate:dd MMM} to {toDate:dd MMM} ({finalStatus})");
            await _db.SaveChangesAsync();

            TempData["Success"] = "Leave saved.";
            return Back();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DecideLeave(int id, int courseId, string? decision)
        {
            var leave = await _db.TeacherLeaves.Include(l => l.Teacher).FirstOrDefaultAsync(l => l.Id == id);
            if (leave == null) return NotFound();

            var back = RedirectToAction(nameof(OpenCourse), new { id = courseId, view = "leave" });

            var status = decision == "approve" ? "Approved" : decision == "reject" ? "Rejected" : null;
            if (status == null) return back;

            if (status == "Approved" && await _db.TeacherLeaves.AnyAsync(l => l.Id != id
                                                                              && l.TeacherId == leave.TeacherId
                                                                              && l.Status == "Approved"
                                                                              && l.FromDate <= leave.ToDate
                                                                              && l.ToDate >= leave.FromDate))
            {
                TempData["Error"] = "This teacher already has an approved leave in these dates.";
                return back;
            }

            leave.Status = status;
            leave.DecidedBy = User.Identity?.Name;
            Log(status + " leave", $"{leave.Teacher?.FullName}, {leave.FromDate:dd MMM} to {leave.ToDate:dd MMM}");
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Leave {status.ToLowerInvariant()}.";
            return back;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLeave(int id, int courseId)
        {
            var leave = await _db.TeacherLeaves.Include(l => l.Teacher).FirstOrDefaultAsync(l => l.Id == id);
            if (leave != null)
            {
                _db.TeacherLeaves.Remove(leave);
                Log("Deleted leave", $"{leave.Teacher?.FullName}, {leave.FromDate:dd MMM} to {leave.ToDate:dd MMM}");
                await _db.SaveChangesAsync();
                TempData["Success"] = "Leave deleted.";
            }

            return RedirectToAction(nameof(OpenCourse), new { id = courseId, view = "leave" });
        }

        // ================= Export =================

        // The teacher directory with contact details (Admin)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExportCsv(int? categoryId, int? courseId)
        {
            var links = await _db.TeacherCourses.AsNoTracking().ToListAsync();
            var courses = await _db.Courses.AsNoTracking().ToListAsync();
            var teachers = await _db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync();

            HashSet<int>? inScope = null;
            if (courseId.HasValue)
                inScope = new HashSet<int> { courseId.Value };
            else if (categoryId.HasValue)
                inScope = courses.Where(c => c.CategoryId == categoryId.Value).Select(c => c.Id).ToHashSet();

            var rows = new List<string[]> { new[] { "Name", "Designation", "Experience (years)", "Status", "Email", "Phone", "Courses" } };

            foreach (var t in teachers)
            {
                var taught = courses
                    .Where(c => links.Any(l => l.TeacherId == t.Id && l.CourseId == c.Id))
                    .ToList();

                if (inScope != null && !taught.Any(c => inScope.Contains(c.Id))) continue;

                rows.Add(new[]
                {
                    t.FullName, t.Designation, t.ExperienceYears.ToString(CultureInfo.InvariantCulture),
                    t.Status, t.Email ?? "", t.Phone ?? "",
                    string.Join("; ", taught.Select(c => c.Title))
                });
            }

            return File(CourseCsv.Build(rows), "text/csv", "teachers.csv");
        }

        // ================= helpers =================

        // Viewers see Active courses only
        private IQueryable<Course> VisibleCourses()
        {
            var query = _db.Courses.AsNoTracking();
            if (!IsAdmin) query = query.Where(c => c.Status == CourseOptions.Active || c.Status == CourseOptions.Paused);
            return query;
        }

        // Inactive teachers are visible to Admin only
        private IQueryable<Teacher> VisibleTeachers()
        {
            var query = _db.Teachers.AsNoTracking();
            if (!IsAdmin) query = query.Where(t => t.Status != "Inactive");
            return query;
        }

        private async Task<List<Course>> CoursesOf(int teacherId)
        {
            var ids = await _db.TeacherCourses
                .Where(l => l.TeacherId == teacherId)
                .Select(l => l.CourseId)
                .ToListAsync();

            return await VisibleCourses()
                .Include(c => c.Category)
                .Where(c => ids.Contains(c.Id))
                .OrderBy(c => c.Title)
                .ToListAsync();
        }

        private async Task<Dictionary<int, string>> TitlesOf(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return await _db.Courses.IgnoreQueryFilters().AsNoTracking()
                .Where(c => list.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Title);
        }

        // The numbers for one scope: a course, a category, or all categories
        private async Task<TeacherInsights?> LoadInsights(int? categoryId, int? courseId)
        {
            var admin = IsAdmin;

            if (courseId.HasValue)
            {
                var course = await VisibleCourses().FirstOrDefaultAsync(c => c.Id == courseId.Value);
                if (course == null) return null;

                return await TeacherStats.Load(_db, course.Title, new List<int> { course.Id }, course.CategoryId, course.Id, admin);
            }

            var query = VisibleCourses();
            var title = "All categories";

            if (categoryId.HasValue)
            {
                var category = await _db.CourseCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId.Value);
                if (category == null) return null;

                query = query.Where(c => c.CategoryId == category.Id);
                title = category.Name;
            }

            var ids = await query.Select(c => c.Id).ToListAsync();
            return await TeacherStats.Load(_db, title, ids, categoryId, null, admin);
        }

        private static ReportData BuildReport(TeacherInsights ins) => new()
        {
            Title = $"Teacher report: {ins.Title}",
            Header = new[] { "Teacher", "Designation", "Experience (yrs)", "Status", "Courses", "Hours a week", "Rating" },
            Rows = ins.Rows.Select(r => new[]
            {
                r.Teacher.FullName,
                r.Teacher.Designation,
                r.Teacher.ExperienceYears.ToString(CultureInfo.InvariantCulture),
                r.Teacher.Status,
                r.Courses.ToString(CultureInfo.InvariantCulture),
                r.Hours.ToString("0.#", CultureInfo.InvariantCulture),
                r.Reviews == 0 ? "-" : r.AvgRating.ToString("0.0", CultureInfo.InvariantCulture) + " (" + r.Reviews + ")"
            }).ToList(),
            Footer = new[]
            {
                "Total",
                ins.Teachers + " teachers",
                "", "", "",
                ins.TotalHours.ToString("0.#", CultureInfo.InvariantCulture),
                ins.ReviewCount == 0 ? "-" : ins.AverageRating.ToString("0.0", CultureInfo.InvariantCulture)
            }
        };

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
                    Count = c.Courses.Count(x => admin || x.Status == CourseOptions.Active || x.Status == CourseOptions.Paused)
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

        private async Task<TeacherFormViewModel> BuildForm(TeacherFormViewModel vm)
        {
            vm.Categories = await LoadCategories();
            vm.Courses = await _db.Courses.AsNoTracking().OrderBy(c => c.Title).ToListAsync();

            if (!vm.Categories.Any(c => c.Id == vm.CategoryId))
                vm.CategoryId = vm.Categories.FirstOrDefault()?.Id ?? 0;

            return vm;
        }

        private async Task<AssignViewModel> BuildAssign(Teacher teacher, HashSet<int> selected) => new()
        {
            Teacher = teacher,
            Categories = await LoadCategories(),
            Courses = await _db.Courses.AsNoTracking().OrderBy(c => c.Title).ToListAsync(),
            Selected = selected
        };

        private async Task ValidateTeacher(Teacher teacher, int? ignoreId)
        {
            if (!TeacherOptions.Designations.Contains(teacher.Designation))
                ModelState.AddModelError(nameof(teacher.Designation), "Choose a valid designation.");

            if (!TeacherOptions.Statuses.Contains(teacher.Status))
                ModelState.AddModelError(nameof(teacher.Status), "Choose a valid status.");

            if (!string.IsNullOrWhiteSpace(teacher.Email))
            {
                var email = teacher.Email.Trim().ToLower();
                var other = ignoreId ?? 0;

                if (await _db.Teachers.AnyAsync(t => t.Email != null && t.Email.ToLower() == email && t.Id != other))
                    ModelState.AddModelError(nameof(teacher.Email), "A teacher with this email already exists.");
            }
        }

        // A teacher must have at least one course, and all of them must be in the chosen category
        private async Task ValidateCourses(int categoryId, int[] courseIds)
        {
            if (courseIds.Length == 0)
            {
                ModelState.AddModelError("", "Choose at least one course.");
                return;
            }

            var matching = await _db.Courses.CountAsync(c => c.CategoryId == categoryId && courseIds.Contains(c.Id));
            if (matching != courseIds.Length)
                ModelState.AddModelError("", "The chosen courses must belong to the chosen category.");
        }

        // A teacher cannot have two classes at the same time, in any course
        private async Task<string?> FindSlotClash(int teacherId, int day, TimeOnly start, TimeOnly end)
        {
            var others = await _db.ClassSlots.AsNoTracking()
                .Where(s => s.TeacherId == teacherId && s.Day == day)
                .ToListAsync();

            var hit = others.FirstOrDefault(s => s.Start < end && start < s.End);
            if (hit == null) return null;

            var title = (await TitlesOf(new[] { hit.CourseId })).GetValueOrDefault(hit.CourseId, "another course");
            return $"Clash: this teacher already teaches {title} on {ScheduleUi.DayName(day)} from {ScheduleUi.Time(hit.Start)} to {ScheduleUi.Time(hit.End)}.";
        }

        // The substitute must exist, be a different active teacher, not be on leave, and be free at the class times
        private async Task<string?> CheckSubstitute(int teacherId, Teacher? substitute, DateOnly from, DateOnly to)
        {
            if (substitute == null) return "The chosen substitute was not found.";
            if (substitute.Id == teacherId) return "A teacher cannot be their own substitute.";
            if (substitute.Status == "Inactive") return "An inactive teacher cannot be a substitute.";

            if (await _db.TeacherLeaves.AnyAsync(l => l.TeacherId == substitute.Id
                                                      && l.Status == "Approved"
                                                      && l.FromDate <= to
                                                      && l.ToDate >= from))
                return $"{substitute.FullName} is on leave in these dates.";

            // the weekdays that fall inside the leave (a week or longer covers every day)
            var days = new HashSet<int>();
            for (var d = from; d <= to && days.Count < 7; d = d.AddDays(1))
                days.Add((int)d.DayOfWeek);

            var mine = await _db.ClassSlots.AsNoTracking()
                .Where(s => s.TeacherId == teacherId && days.Contains(s.Day))
                .ToListAsync();
            var theirs = await _db.ClassSlots.AsNoTracking()
                .Where(s => s.TeacherId == substitute.Id && days.Contains(s.Day))
                .ToListAsync();

            foreach (var a in mine)
            {
                var hit = theirs.FirstOrDefault(b => b.Day == a.Day && b.Start < a.End && a.Start < b.End);
                if (hit != null)
                    return $"{substitute.FullName} is busy on {ScheduleUi.DayName(a.Day)} from {ScheduleUi.Time(hit.Start)} to {ScheduleUi.Time(hit.End)}.";
            }

            return null;
        }

        // Same Activity log as the Course List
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

        private static string FileName(string title, string ext)
        {
            var bad = Path.GetInvalidFileNameChars();
            var clean = new string(title.Select(ch => bad.Contains(ch) ? '-' : ch).ToArray()).Trim();
            return (clean.Length == 0 ? "teacher" : clean) + "." + ext;
        }
    }
}