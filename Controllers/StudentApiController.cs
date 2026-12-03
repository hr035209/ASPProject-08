

using System.Globalization;
using ASPProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Controllers
{
    // JSON data source for the Students DataTable (client-side and server-side modes).
    // The tab and the filters of the page arrive as query values.
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/students")]
    public class StudentApiController : ControllerBase
    {
        private readonly MyDBContest _db;

        public StudentApiController(MyDBContest db)
        {
            _db = db;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Get()
        {
            var q = Request.Query;
            var scoped = await ApplyScope(_db.Students.AsNoTracking().Include(s => s.Batch));

            // CLIENT-SIDE mode: DataTables sends no "draw", so return every row of the tab once
            if (!q.ContainsKey("draw"))
            {
                var rows = await scoped.OrderBy(s => s.Id).ToListAsync();
                return Ok(new { data = rows.Select(ToRow) });
            }

            // SERVER-SIDE mode: paging, search and sorting are done in the database
            int draw = int.TryParse(q["draw"].ToString(), out var d) ? d : 0;
            int start = int.TryParse(q["start"].ToString(), out var st) ? Math.Max(st, 0) : 0;
            int length = int.TryParse(q["length"].ToString(), out var ln) ? Math.Clamp(ln, 1, 100) : 10;

            var total = await scoped.CountAsync();

            var filtered = scoped;
            var term = q["search[value]"].ToString().Trim();
            if (term.Length > 0)
            {
                var pattern = "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

                filtered = filtered.Where(s =>
                    EF.Functions.ILike(s.FullName, pattern) ||
                    (s.FatherName != null && EF.Functions.ILike(s.FatherName, pattern)) ||
                    (s.Address != null && EF.Functions.ILike(s.Address, pattern)) ||
                    (s.Phone != null && EF.Functions.ILike(s.Phone, pattern)) ||
                    (s.Batch != null && EF.Functions.ILike(s.Batch.Name, pattern)));
            }

            var filteredCount = await filtered.CountAsync();

            // 1 = Full name, 2 = Father's name, 3 = Batch, 4 = Join date, 5 = Status, anything else = Id
            int orderCol = int.TryParse(q["order[0][column]"].ToString(), out var oc) ? oc : 0;
            bool desc = q["order[0][dir]"].ToString() == "desc";

            IOrderedQueryable<Student> ordered = (orderCol, desc) switch
            {
                (1, false) => filtered.OrderBy(s => s.FullName),
                (1, true) => filtered.OrderByDescending(s => s.FullName),
                (2, false) => filtered.OrderBy(s => s.FatherName),
                (2, true) => filtered.OrderByDescending(s => s.FatherName),
                (3, false) => filtered.OrderBy(s => s.Batch != null ? s.Batch.Name : ""),
                (3, true) => filtered.OrderByDescending(s => s.Batch != null ? s.Batch.Name : ""),
                (4, false) => filtered.OrderBy(s => s.EnrolledOn),
                (4, true) => filtered.OrderByDescending(s => s.EnrolledOn),
                (5, false) => filtered.OrderBy(s => s.Status),
                (5, true) => filtered.OrderByDescending(s => s.Status),
                _ => filtered.OrderBy(s => s.Id)
            };

            var page = await ordered.ThenBy(s => s.Id).Skip(start).Take(length).ToListAsync();

            return Ok(new
            {
                draw,
                recordsTotal = total,
                recordsFiltered = filteredCount,
                data = page.Select(ToRow)
            });
        }

        // The tab and the right-hand filters
        private async Task<IQueryable<Student>> ApplyScope(IQueryable<Student> query)
        {
            var q = Request.Query;

            switch (q["tab"].ToString())
            {
                case "present": query = query.Where(s => s.Stage == StudentOptions.Present); break;
                case "past": query = query.Where(s => s.Stage == StudentOptions.Past); break;
                case "leave": query = query.Where(s => s.Stage == StudentOptions.Leave); break;
            }

            var batchId = ToInt(q["batchId"].ToString());
            var courseId = ToInt(q["courseId"].ToString());
            var categoryId = ToInt(q["categoryId"].ToString());

            if (batchId.HasValue)
                query = query.Where(s => s.BatchId == batchId.Value);

            // course and category are reached through the batch
            if (courseId.HasValue || categoryId.HasValue)
            {
                var courses = _db.Courses.AsNoTracking().AsQueryable();
                if (categoryId.HasValue) courses = courses.Where(c => c.CategoryId == categoryId.Value);
                if (courseId.HasValue) courses = courses.Where(c => c.Id == courseId.Value);
                var courseIds = await courses.Select(c => c.Id).ToListAsync();

                var batchIds = await _db.Batches.AsNoTracking()
                    .Where(b => b.CourseId != null && courseIds.Contains(b.CourseId.Value))
                    .Select(b => b.Id)
                    .ToListAsync();

                query = query.Where(s => s.BatchId != null && batchIds.Contains(s.BatchId.Value));
            }

            var status = q["status"].ToString();
            if (StudentOptions.Statuses.Contains(status))
                query = query.Where(s => s.Status == status);

            var gender = q["gender"].ToString();
            if (StudentOptions.Genders.Contains(gender))
                query = query.Where(s => s.Gender == gender);

            var location = q["location"].ToString();
            if (location.Length > 0)
                query = query.Where(s => s.Address == location);

            if (DateOnly.TryParseExact(q["from"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from))
                query = query.Where(s => s.EnrolledOn >= from);

            if (DateOnly.TryParseExact(q["to"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var to))
                query = query.Where(s => s.EnrolledOn <= to);

            switch (q["leave"].ToString())
            {
                case "yes": query = query.Where(s => s.Stage == StudentOptions.Leave); break;
                case "no": query = query.Where(s => s.Stage != StudentOptions.Leave); break;
            }

            return query;
        }

        private static int? ToInt(string value) => int.TryParse(value, out var n) ? n : null;

        private static object ToRow(Student s) => new
        {
            id = s.Id,
            fullName = s.FullName,
            fatherName = s.FatherName ?? "",
            batch = s.Batch?.Name ?? "",
            enrolledOn = string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd}", s.EnrolledOn),
            day = string.Format(CultureInfo.InvariantCulture, "{0:dddd}", s.EnrolledOn),
            status = s.Status,
            stage = s.Stage,
            address = s.Address ?? "",
            phone = s.Phone ?? ""
        };
    }
}