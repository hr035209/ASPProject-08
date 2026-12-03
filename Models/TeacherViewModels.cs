



namespace ASPProject.Models
{
    // One course with its teachers (used on the course picker)
    public class CourseTeachers
    {
        public Course Course { get; set; } = new();
        public List<Teacher> Teachers { get; set; } = new();
    }

    // Teacher List page
    public class TeacherIndexViewModel
    {
        // courses | stats | workload | ratings | report
        public string View { get; set; } = "courses";

        public List<CategoryItem> Categories { get; set; } = new();

        // courses view: the open category. Other views: the scope (null = all categories)
        public CategoryItem? Selected { get; set; }

        public List<CourseTeachers> Courses { get; set; } = new();
        public TeacherInsights? Insights { get; set; }

        public string? Search { get; set; }
        public string Level { get; set; } = "all";

        public int TeacherCount { get; set; }
        public int ActiveCount { get; set; }
        public int OnLeaveCount { get; set; }
    }

    // The inside page of one course
    public class CourseTeachersViewModel
    {
        public Course Course { get; set; } = new();
        public string CategoryName { get; set; } = "";
        public string Color { get; set; } = "#0369a1";

        public List<Teacher> Teachers { get; set; } = new();

        // table | teacher | schedule | workload | stats | ratings | report | leave | addexisting
        public string View { get; set; } = "table";

        public int? HighlightId { get; set; }

        public int ActiveCount { get; set; }
        public int OnLeaveCount { get; set; }
        public double AverageExperience { get; set; }

        // Teachers who are on an approved leave today (teacher id -> last day of the leave)
        public Dictionary<int, DateOnly> OnLeaveUntil { get; set; } = new();

        // ----- view = teacher -----
        public Teacher? Selected { get; set; }
        public List<Course> SelectedCourses { get; set; } = new();
        public List<ClassSlot> SelectedSlots { get; set; } = new();
        public List<TeacherLeave> SelectedLeaves { get; set; } = new();      // Admin only
        public Dictionary<int, string> CourseTitles { get; set; } = new();

        // Reviews of the selected teacher given from this course
        public List<TeacherReview> Reviews { get; set; } = new();
        public TeacherReview? MyReview { get; set; }
        public bool CanReview { get; set; }
        public int ReviewCount => Reviews.Count;
        public double ReviewAverage => Reviews.Count == 0 ? 0 : Math.Round(Reviews.Average(r => r.Rating), 1);

        // ----- view = schedule -----
        public List<ClassSlot> CourseSlots { get; set; } = new();

        // ----- view = workload, stats, ratings, report -----
        public TeacherInsights? Insights { get; set; }

        // ----- view = leave (Admin) -----
        public List<TeacherLeave> Leaves { get; set; } = new();
        public List<Teacher> SubstituteChoices { get; set; } = new();

        // ----- view = addexisting (Admin) -----
        public List<Teacher> Available { get; set; } = new();
    }

    public class TeacherFormViewModel
    {
        public Teacher Teacher { get; set; } = new();
        public int CategoryId { get; set; }
        public List<int> CourseIds { get; set; } = new();
        public List<CategoryItem> Categories { get; set; } = new();
        public List<Course> Courses { get; set; } = new();     // courses of every category
    }

    public class AssignViewModel
    {
        public Teacher Teacher { get; set; } = new();
        public List<CategoryItem> Categories { get; set; } = new();
        public List<Course> Courses { get; set; } = new();
        public HashSet<int> Selected { get; set; } = new();
    }

    public class TeacherDetailsViewModel
    {
        public Teacher Teacher { get; set; } = new();
        public List<Course> Courses { get; set; } = new();     // Category is loaded
    }
}