

namespace ASPProject.Models
{
    public static class CourseOptions
    {
        // Status, set by the Admin
        public const string Active = "Active";       // visible to everyone
        public const string Inactive = "Inactive";   // Admin only
        public const string Paused = "Paused";       // visible to everyone, shown as "On a break"
        public const string Draft = "Draft";         // Admin only

        public static readonly string[] Statuses = { Active, Inactive, Paused, Draft };
        public static readonly string[] Levels = { "Beginner", "Intermediate", "Advanced" };

        // Stage, worked out from the start and end dates
        public const string Present = "Present";     // running now (also: no dates)
        public const string Past = "Past";           // the end date has passed
        public const string Future = "Future";       // the start date has not come yet

        public const int BinDays = 30;   // days a deleted item stays in the Recycle bin
        public const int NewDays = 7;    // a course is "New" for this many days

        public static string Stage(DateOnly? start, DateOnly? end, DateOnly today)
        {
            if (end.HasValue && end.Value < today) return Past;
            if (start.HasValue && start.Value > today) return Future;
            return Present;
        }

        public static string StatusClass(string status) => status switch
        {
            Active => "bd-ac",
            Paused => "bd-nw",
            _ => "bd-dr"
        };

        // viewers read "On a break" instead of "Paused"
        public static string StatusText(string status, bool admin) =>
            status == Paused && !admin ? "On a break" : status;

        public static string StatusHint(string status) => status switch
        {
            Inactive => "Inactive (hidden from viewers)",
            Paused => "Paused (viewers see \"On a break\")",
            Draft => "Draft (hidden from viewers)",
            _ => status
        };
    }
}