


namespace ASPProject.Models
{
    public class TeacherStat
    {
        public Teacher Teacher { get; set; } = new();
        public int Courses { get; set; }
        public int Classes { get; set; }
        public double Hours { get; set; }
        public int Reviews { get; set; }
        public double AvgRating { get; set; }       // 0 when there is no review
        public bool Overloaded { get; set; }
    }

    // The numbers behind Statistics, Workload, Ratings and Report for one scope
    public class TeacherInsights
    {
        public string Title { get; set; } = "All categories";
        public int? CategoryId { get; set; }
        public int? CourseId { get; set; }
        public List<TeacherStat> Rows { get; set; } = new();

        // Stars[5] = number of 5 star reviews ... Stars[1]
        public int[] Stars { get; set; } = new int[6];

        public int Teachers => Rows.Count;
        public int Active => Rows.Count(r => r.Teacher.Status == TeacherOptions.Active);
        public int OnLeave => Rows.Count(r => r.Teacher.Status == "On leave");

        public double AverageExperience =>
            Rows.Count == 0 ? 0 : Math.Round(Rows.Average(r => r.Teacher.ExperienceYears), 1);

        public double TotalHours => Math.Round(Rows.Sum(r => r.Hours), 1);

        public int ReviewCount => Stars.Skip(1).Sum();

        public double AverageRating => ReviewCount == 0
            ? 0
            : Math.Round(Enumerable.Range(1, 5).Sum(s => s * Stars[s]) / (double)ReviewCount, 1);
    }
}