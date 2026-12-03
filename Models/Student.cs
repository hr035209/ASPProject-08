
using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [MaxLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(100)]
        [Display(Name = "Father's name")]
        public string? FatherName { get; set; }

        [MaxLength(10)]
        public string? Gender { get; set; }

        [MaxLength(30)]
        public string? Phone { get; set; }

        // Used as the student's location
        [MaxLength(250)]
        [Display(Name = "Address / Location")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Join date is required.")]
        [Display(Name = "Join date")]
        public DateOnly EnrolledOn { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        public int? BatchId { get; set; }
        public Batch? Batch { get; set; }

        // Active or Inactive
        [MaxLength(20)]
        public string Status { get; set; } = StudentOptions.Active;

        // Present (current), Past (finished the course) or Leave (left in the middle)
        [MaxLength(20)]
        public string Stage { get; set; } = StudentOptions.Present;

        [Display(Name = "Left on")]
        public DateOnly? LeftOn { get; set; }

        [MaxLength(300)]
        [Display(Name = "Reason")]
        public string? LeaveReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [MaxLength(100)]
        public string? UpdatedBy { get; set; }
    }
}