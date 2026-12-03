

using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public class Batch
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Batch name is required.")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        // The course of this batch (no foreign key, because courses use a Recycle bin)
        [Display(Name = "Course")]
        public int? CourseId { get; set; }

        [MaxLength(20)]
        public string Shift { get; set; } = "Morning";

        [Display(Name = "Start date")]
        public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        // 0 means no limit
        [Range(0, 1000)]
        public int Capacity { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        public List<Student> Students { get; set; } = new();
    }
}