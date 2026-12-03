

using System.Globalization;
using ASPProject.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ASPProject.Services
{
    public static class PdfExporter
    {
        static PdfExporter()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static byte[] ForCourse(Course c)
        {
            var fee = c.Fee?.ToString("N2", CultureInfo.InvariantCulture) ?? "Not set";

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("ASPProject").FontSize(10).FontColor(Colors.Grey.Darken1);
                        col.Item().Text(c.Title).FontSize(22).Bold();
                        col.Item().Text(c.Category?.Name ?? "").FontColor(Colors.Blue.Darken2);
                    });

                    page.Content().PaddingVertical(16).Column(col =>
                    {
                        col.Spacing(12);

                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text(t => { t.Span("Duration: ").SemiBold(); t.Span(c.Duration ?? "Not set"); });
                            row.RelativeItem().Text(t => { t.Span("Fee: ").SemiBold(); t.Span(fee); });
                        });

                        Section(col, "Description", c.Description);
                        Section(col, "Syllabus", c.Syllabus);
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf();
        }

        public static byte[] ForTeacher(Teacher t, IList<string> courses, bool showContact)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("ASPProject").FontSize(10).FontColor(Colors.Grey.Darken1);
                        col.Item().Text(t.FullName).FontSize(22).Bold();
                        col.Item().Text(t.Designation).FontColor(Colors.Blue.Darken2);
                    });

                    page.Content().PaddingVertical(16).Column(col =>
                    {
                        col.Spacing(12);

                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text(x => { x.Span("Experience: ").SemiBold(); x.Span($"{t.ExperienceYears} years"); });
                            row.RelativeItem().Text(x => { x.Span("Status: ").SemiBold(); x.Span(t.Status); });
                        });

                        if (showContact)
                        {
                            col.Item().Text(x => { x.Span("Email: ").SemiBold(); x.Span(t.Email ?? "Not set"); });
                            col.Item().Text(x => { x.Span("Phone: ").SemiBold(); x.Span(t.Phone ?? "Not set"); });
                        }

                        Section(col, "Bio", t.Bio);
                        Section(col, "Qualifications", t.Qualifications);

                        if (courses.Count > 0)
                        {
                            col.Item().Text("Courses").FontSize(14).Bold();
                            foreach (var title in courses)
                                col.Item().Text("• " + title);
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf();
        }

        public static byte[] ForReport(ReportData d)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("ASPProject").FontSize(10).FontColor(Colors.Grey.Darken1);
                        col.Item().Text(d.Title).FontSize(20).Bold();
                    });

                    page.Content().PaddingVertical(16).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            for (var i = 1; i < d.Header.Length; i++) columns.RelativeColumn(1);
                        });

                        table.Header(h =>
                        {
                            foreach (var text in d.Header)
                                h.Cell().Background(Colors.Blue.Lighten4).Padding(6).Text(text).SemiBold();
                        });

                        foreach (var row in d.Rows)
                            foreach (var cell in row)
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(cell);

                        if (d.Footer != null)
                            foreach (var cell in d.Footer)
                                table.Cell().Padding(6).Text(cell).Bold();
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf();
        }

        private static void Section(ColumnDescriptor col, string title, string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            col.Item().Text(title).FontSize(14).Bold();
            col.Item().Text(text);
        }
    }
}