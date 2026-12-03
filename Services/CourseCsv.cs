

using System.Text;

namespace ASPProject.Services
{
    // Writes a CSV file that opens correctly in Excel
    public static class CourseCsv
    {
        public static byte[] Build(IEnumerable<string[]> rows)
        {
            var sb = new StringBuilder();
            foreach (var row in rows)
                sb.AppendLine(string.Join(",", row.Select(Cell)));

            return Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();
        }

        private static string Cell(string? value)
        {
            value ??= "";

            // Stop a cell from being read as a spreadsheet formula
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
                value = "'" + value;

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                value = "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }
    }
}