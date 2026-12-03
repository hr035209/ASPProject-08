



namespace ASPProject.Models
{
    public static class TeacherOptions
    {
        public const string Active = "Active";

        // Inactive teachers are hidden from everyone except Admin
        public static readonly string[] Statuses = { "Active", "On leave", "Inactive" };

        public static readonly string[] Designations =
            { "Professor", "Senior Instructor", "Lecturer", "Assistant Lecturer" };
    }
}