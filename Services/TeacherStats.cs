

using ASPProject.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPProject.Services
{
    public static class TeacherStats
    {
        // Builds the numbers for the teachers of the given courses.
        // Hours, classes and course counts cover everything a teacher does.
        // Reviews count only when they were given from one of the given courses.
        public static async Task<TeacherInsights> Load(
            MyDBContest db, string title, List<int> courseIds, int? categoryId, int? courseId, bool admin)
        {
            var teacherIds = await db.TeacherCourses.AsNoTracking()
                .Where(l => courseIds.Contains(l.CourseId))
                .Select(l => l.TeacherId)
                .Distinct()
                .ToListAsync();

            var teachers = await db.Teachers.AsNoTracking()
                .Where(t => teacherIds.Contains(t.Id) && (admin || t.Status != "Inactive"))
                .OrderBy(t => t.FullName)
                .ToListAsync();

            var ids = teachers.Select(t => t.Id).ToList();

            var slots = await db.ClassSlots.AsNoTracking()
                .Where(s => ids.Contains(s.TeacherId))
                .ToListAsync();

            // only courses that are not in the Recycle bin
            var courseCounts = await db.TeacherCourses.AsNoTracking()
                .Where(l => ids.Contains(l.TeacherId) && db.Courses.Any(c => c.Id == l.CourseId))
                .GroupBy(l => l.TeacherId)
                .Select(g => new { TeacherId = g.Key, Count = g.Count() })
                .ToListAsync();

            var reviews = await db.TeacherReviews.AsNoTracking()
                .Where(r => ids.Contains(r.TeacherId) && courseIds.Contains(r.CourseId))
                .ToListAsync();

            var insights = new TeacherInsights { Title = title, CategoryId = categoryId, CourseId = courseId };

            foreach (var t in teachers)
            {
                var mine = slots.Where(s => s.TeacherId == t.Id).ToList();
                var hours = Math.Round(mine.Sum(s => ScheduleUi.Hours(s.Start, s.End)), 1);
                var given = reviews.Where(r => r.TeacherId == t.Id).ToList();

                insights.Rows.Add(new TeacherStat
                {
                    Teacher = t,
                    Courses = courseCounts.FirstOrDefault(c => c.TeacherId == t.Id)?.Count ?? 0,
                    Classes = mine.Count,
                    Hours = hours,
                    Reviews = given.Count,
                    AvgRating = given.Count == 0 ? 0 : Math.Round(given.Average(r => r.Rating), 1),
                    Overloaded = hours > ScheduleUi.MaxWeeklyHours
                });
            }

            foreach (var r in reviews)
                insights.Stars[Math.Clamp(r.Rating, 1, 5)]++;

            return insights;
        }
    }
}