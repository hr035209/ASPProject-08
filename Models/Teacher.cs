


using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public class Teacher
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = "";

        [Required, StringLength(50)]
        public string Designation { get; set; } = "Lecturer";

        [EmailAddress, StringLength(150)]
        public string? Email { get; set; }

        [StringLength(30)]
        public string? Phone { get; set; }

        [Range(0, 60)]
        public int ExperienceYears { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = TeacherOptions.Active;

        [StringLength(2000)]
        public string? Bio { get; set; }

        [StringLength(2000)]
        public string? Qualifications { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [StringLength(100)]
        public string? UpdatedBy { get; set; }

        public List<TeacherCourse> Assignments { get; set; } = new();
        public List<ClassSlot> Slots { get; set; } = new();
        public List<TeacherLeave> Leaves { get; set; } = new();
        public List<TeacherReview> Reviews { get; set; } = new();
    }
}