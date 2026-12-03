

using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public class CourseCategory
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = "";

        // Recycle bin
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        public List<Course> Courses { get; set; } = new();
    }
}