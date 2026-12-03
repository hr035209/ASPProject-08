


using System.ComponentModel.DataAnnotations;

namespace ASPProject.Models
{
    // One line of the Activity log
    public class CourseActivity
    {
        public int Id { get; set; }

        public DateTime At { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string UserName { get; set; } = "";

        [StringLength(50)]
        public string Action { get; set; } = "";

        [StringLength(300)]
        public string Item { get; set; } = "";
    }
}