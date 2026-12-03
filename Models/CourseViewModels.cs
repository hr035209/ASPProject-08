

namespace ASPProject.Models
{
    public class CategoryItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int CourseCount { get; set; }
        public string Color { get; set; } = "#0369a1";
        public string Code { get; set; } = "";
    }

    public class CourseIndexViewModel
    {
        // courses | overview | stats | report | saved | addcourse | addcategory | deletecategory | log | bin
        public string View { get; set; } = "overview";

        public List<CategoryItem> Categories { get; set; } = new();

        // Courses view: the open category. Overview/Statistics/Report: the scope (null = all categories).
        public CategoryItem? Selected { get; set; }

        // Courses of Selected (one page of them in the Courses view)
        public List<Course> Courses { get; set; } = new();

        public int TotalCourses { get; set; }

        // ----- Courses view: tab, search, sort, filter, paging -----
        public string? Search { get; set; }
        public string Sort { get; set; } = "name";             // name | newest | duration | fee

        // all | active | inactive | paused | draft | present | past | future
        public string Tab { get; set; } = "all";

        // How many courses each tab holds (for the number beside the tab name)
        public Dictionary<string, int> TabCounts { get; set; } = new();

        public string DurationFilter { get; set; } = "any";    // any | short | medium | long
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalFiltered { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalFiltered / (double)PageSize));

        // Course ids the current user saved (star)
        public HashSet<int> SavedIds { get; set; } = new();

        // ----- Saved courses view -----
        public List<Course> SavedCourses { get; set; } = new();

        // ----- Activity log view -----
        public List<CourseActivity> Activities { get; set; } = new();
        public string LogAction { get; set; } = "all";         // all | added | edited | moved | deleted | restored
        public int LogDays { get; set; } = 7;                  // 7 | 30 | 0 (all)

        // ----- Recycle bin view -----
        public List<Course> BinCourses { get; set; } = new();
        public List<CourseCategory> BinCategories { get; set; } = new();
    }

    public class ScopeBarModel
    {
        public string View { get; set; } = "overview";
        public List<CategoryItem> Categories { get; set; } = new();
        public int? SelectedId { get; set; }
    }

    // One table that is written to PDF or Word
    public class ReportData
    {
        public string Title { get; set; } = "";
        public string[] Header { get; set; } = Array.Empty<string>();
        public List<string[]> Rows { get; set; } = new();
        public string[]? Footer { get; set; }
    }
}