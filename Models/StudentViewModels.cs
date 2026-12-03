

using System.Text.RegularExpressions;

namespace ASPProject.Models
{
    public class FilterOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class StudentIndexViewModel
    {
        public int TotalStudents { get; set; }
        public int ActiveStudents { get; set; }
        public int InactiveStudents { get; set; }
        public int BatchCount { get; set; }
        public int CourseCount { get; set; }
        public int JoinedThisMonth { get; set; }
        public int LeftThisMonth { get; set; }

        public List<FilterOption> CategoryOptions { get; set; } = new();
        public List<FilterOption> CourseOptions { get; set; } = new();
        public List<FilterOption> BatchOptions { get; set; } = new();
        public List<string> Locations { get; set; } = new();
    }

    public class BatchRow
    {
        public Batch Batch { get; set; } = new();
        public string CourseTitle { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int StudentCount { get; set; }
        public int PresentCount { get; set; }
    }
}