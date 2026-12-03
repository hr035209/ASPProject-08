

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ASPProject.Services
{
    public static class CourseUi
    {
        public static readonly string[] Palette =
            { "#0369a1", "#6d28d9", "#b45309", "#15803d", "#be123c", "#0e7490" };

        public static string Color(int index) => Palette[index % Palette.Length];

        // Two-letter tile text: "Computer Network" -> "CO"
        public static string Code(string? text)
        {
            var t = (text ?? "").Trim();
            if (t.Length == 0) return "?";
            return (t.Length >= 2 ? t[..2] : t).ToUpperInvariant();
        }

        // "4 Month" -> 4, "1 Year" -> 12, "6 Weeks" -> 2. Unknown -> 0.
        public static int Months(string? duration)
        {
            if (string.IsNullOrWhiteSpace(duration)) return 0;
            var m = Regex.Match(duration, @"\d+");
            if (!m.Success || !int.TryParse(m.Value, out var n)) return 0;

            var d = duration.ToLowerInvariant();
            if (d.Contains("year")) return n * 12;
            if (d.Contains("week")) return (int)Math.Ceiling(n / 4.0);
            if (d.Contains("day")) return (int)Math.Ceiling(n / 30.0);
            return n;
        }

        private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Enc(string s) => WebUtility.HtmlEncode(s);
        private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

        public static string Bars(IList<(string Label, double Value, string Color)> items, string aria)
        {
            if (items.Count == 0) return "";

            var sb = new StringBuilder();
            sb.Append($"<svg viewBox=\"0 0 300 190\" width=\"100%\" role=\"img\" aria-label=\"{Enc(aria)}\">");
            sb.Append("<g stroke=\"currentColor\" stroke-opacity=\".15\">");
            foreach (var y in new[] { 150, 110, 70, 30 })
                sb.Append($"<line x1=\"20\" y1=\"{y}\" x2=\"290\" y2=\"{y}\"/>");
            sb.Append("</g>");

            var slot = 270.0 / items.Count;
            var barW = Math.Min(40.0, slot - 8);
            var max = Math.Max(1.0, items.Max(it => it.Value));
            var maxLen = slot < 50 ? 5 : 10;

            for (var i = 0; i < items.Count; i++)
            {
                var (label, value, color) = items[i];
                var h = value / max * 120;
                var x = 20 + slot * i + (slot - barW) / 2;
                var mid = x + barW / 2;

                sb.Append($"<rect x=\"{N(x)}\" y=\"{N(150 - h)}\" width=\"{N(barW)}\" height=\"{N(h)}\" rx=\"6\" fill=\"{color}\"/>");
                sb.Append($"<text x=\"{N(mid)}\" y=\"{N(144 - h)}\" text-anchor=\"middle\" font-size=\"13\" font-weight=\"600\" fill=\"currentColor\">{N(value)}</text>");
                sb.Append($"<text x=\"{N(mid)}\" y=\"172\" text-anchor=\"middle\" font-size=\"12\" fill=\"currentColor\" fill-opacity=\".7\">{Enc(Cut(label, maxLen))}</text>");
            }

            sb.Append("</svg>");
            return sb.ToString();
        }

        public static string Donut(IList<(double Value, string Color)> segs, string center, string sub, string aria)
        {
            var total = segs.Sum(s => s.Value);
            if (total <= 0) return "";

            const double circ = 2 * Math.PI * 40;
            var sb = new StringBuilder();
            sb.Append($"<svg viewBox=\"0 0 120 120\" width=\"150\" height=\"150\" role=\"img\" aria-label=\"{Enc(aria)}\">");
            sb.Append("<g transform=\"rotate(-90 60 60)\" fill=\"none\" stroke-width=\"22\">");

            var offset = 0.0;
            foreach (var (value, color) in segs)
            {
                var len = value / total * circ;
                sb.Append($"<circle cx=\"60\" cy=\"60\" r=\"40\" stroke=\"{color}\" stroke-dasharray=\"{N(len)} {N(circ - len)}\" stroke-dashoffset=\"{N(-offset)}\"/>");
                offset += len;
            }

            sb.Append("</g>");
            sb.Append($"<text x=\"60\" y=\"62\" text-anchor=\"middle\" font-size=\"18\" font-weight=\"700\" fill=\"currentColor\">{Enc(center)}</text>");
            sb.Append($"<text x=\"60\" y=\"76\" text-anchor=\"middle\" font-size=\"9\" fill=\"currentColor\" fill-opacity=\".7\">{Enc(sub)}</text>");
            sb.Append("</svg>");
            return sb.ToString();
        }
    }
}