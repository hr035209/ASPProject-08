

using ASPProject.Services;
using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    // One weekly class: a teacher teaches a course on a day, from a start time to an end time
    public class ClassSlot
    {
        public int Id { get; set; }

        public int TeacherId { get; set; }
        public int CourseId { get; set; }

        // 0 = Sunday ... 6 = Saturday (same numbers as System.DayOfWeek)
        public int Day { get; set; }

        public TimeOnly Start { get; set; }
        public TimeOnly End { get; set; }

        [StringLength(50)]
        public string? Room { get; set; }

        public Teacher? Teacher { get; set; }
    }
}