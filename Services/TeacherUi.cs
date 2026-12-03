

namespace ASPProject.Services
{
    public static class TeacherUi
    {
        // "Nusrat Karim" -> "NK"
        public static string Initials(string? name)
        {
            var parts = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
            return (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }

        public static string StatusClass(string status) =>
            status == "Active" ? "bd-ac" : status == "On leave" ? "bd-nw" : "bd-dr";
    }
}