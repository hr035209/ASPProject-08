

using System.Globalization;

namespace ASPProject.Services
{
    public static class ScheduleUi
    {
        // The week starts on Saturday
        public static readonly int[] Order = { 6, 0, 1, 2, 3, 4, 5 };

        // More than this many teaching hours a week is flagged as overloaded
        public const double MaxWeeklyHours = 20;

        public static string DayName(int day) => day switch
        {
            0 => "Sunday",
            1 => "Monday",
            2 => "Tuesday",
            3 => "Wednesday",
            4 => "Thursday",
            5 => "Friday",
            6 => "Saturday",
            _ => "?"
        };

        public static string Short(int day) => DayName(day)[..3];

        public static string Time(TimeOnly t) => t.ToString("h:mm tt", CultureInfo.InvariantCulture);

        public static double Hours(TimeOnly start, TimeOnly end) => (end - start).TotalHours;
    }
}