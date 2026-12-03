


namespace ASPProject.Models
{
    // Which teacher teaches which course
    public class TeacherCourse
    {
        public int TeacherId { get; set; }
        public int CourseId { get; set; }
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public Teacher? Teacher { get; set; }
    }
}