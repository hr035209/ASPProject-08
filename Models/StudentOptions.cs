

namespace ASPProject.Models
{
    public static class StudentOptions
    {
        public const string Active = "Active";
        public const string Present = "Present";
        public const string Past = "Past";
        public const string Leave = "Leave";

        public static readonly string[] Statuses = { "Active", "Inactive" };
        public static readonly string[] Stages = { "Present", "Past", "Leave" };
        public static readonly string[] Genders = { "Male", "Female", "Other" };
        public static readonly string[] Shifts = { "Morning", "Afternoon", "Evening" };
        public static readonly string[] BatchStatuses = { "Active", "Closed" };
    }
}