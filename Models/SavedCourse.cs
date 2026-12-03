

namespace ASPProject.Models
{
    // A course a user saved (the star button)
    public class SavedCourse
    {
        public int UserId { get; set; }
        public int CourseId { get; set; }
        public DateTime SavedAt { get; set; } = DateTime.UtcNow;
    }
}