


using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    // A student's rating of a teacher, given from a course
    public class TeacherReview
    {
        public int Id { get; set; }

        public int TeacherId { get; set; }
        public int CourseId { get; set; }

        // The student (AppUser id)
        public int UserId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [StringLength(500)]
        public string? Comment { get; set; }

        public bool Anonymous { get; set; }

        // The name at the time of the review
        [StringLength(100)]
        public string AuthorName { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public Teacher? Teacher { get; set; }
    }
}