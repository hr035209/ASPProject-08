


using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    public static class LeaveOptions
    {
        public static readonly string[] Statuses = { "Pending", "Approved", "Rejected" };
    }

    public class TeacherLeave
    {
        public int Id { get; set; }

        public int TeacherId { get; set; }

        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }

        [StringLength(300)]
        public string? Reason { get; set; }

        // Pending, Approved or Rejected
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        // The teacher who covers the classes (optional)
        public int? SubstituteTeacherId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string? DecidedBy { get; set; }

        public Teacher? Teacher { get; set; }
        public Teacher? Substitute { get; set; }
    }
}