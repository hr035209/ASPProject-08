

using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = "";

        [StringLength(50)]
        public string? Duration { get; set; }

        public decimal? Fee { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [StringLength(4000)]
        public string? Syllabus { get; set; }

        // Active, Inactive, Paused or Draft (see CourseOptions)
        [StringLength(20)]
        public string Status { get; set; } = CourseOptions.Active;

        // Beginner, Intermediate or Advanced
        [StringLength(20)]
        public string Level { get; set; } = "Beginner";

        // The first and the last day of the course. Both are optional.
        [Display(Name = "Start date")]
        public DateOnly? StartDate { get; set; }

        [Display(Name = "End date")]
        public DateOnly? EndDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [StringLength(100)]
        public string? UpdatedBy { get; set; }

        // Recycle bin
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        public int CategoryId { get; set; }
        public CourseCategory? Category { get; set; }
    }
}