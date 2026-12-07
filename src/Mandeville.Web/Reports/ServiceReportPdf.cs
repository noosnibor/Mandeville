using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Mandeville.Web.Reports;

/// <summary>Draws a <see cref="ServiceReport"/> as the attendance letter (A4). It says the same thing as the letter on screen and in the email.</summary>
public static class ServiceReportPdf
{
    private const string Ink = "#12151c";
    private const string Muted = "#667085";
    private const string Line = "#d0d5dd";

    /// <summary>Returns the PDF bytes.</summary>
    public static byte[] Create(ServiceReport r)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(t => t.FontSize(10.5f).FontColor("#344054").LineHeight(1.35f));

                page.Header().PaddingBottom(8).BorderBottom(1.5f).BorderColor(Ink).Text(r.GroupName.ToUpperInvariant()).FontSize(16).SemiBold().FontColor(Ink);

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(8);

                    col.Item().Text(ServiceLetter.Title(r)).FontSize(13).SemiBold().FontColor(Ink);
                    col.Item().Column(c =>
                    {
                        c.Item().Text($"Date: {ServiceLetter.DateText(r)}");
                        c.Item().Text($"To: {r.AddressedTo}");
                    });

                    foreach (var paragraph in Paragraphs(ServiceLetter.Greeting(r))) col.Item().Text(paragraph);

                    foreach (var section in ServiceLetter.Sections(r))
                    {
                        col.Item().ShowEntire().Column(c =>
                        {
                            c.Item().PaddingTop(4).Text(section.Title).SemiBold().FontColor(Ink);
                            foreach (var row in section.Rows) c.Item().Element(x => Row(x, row));
                            if (section.Note is not null) c.Item().PaddingTop(2).Text(section.Note).FontSize(8.5f).FontColor(Muted);
                        });
                    }

                    col.Item().PaddingTop(4).Text("Summary").SemiBold().FontColor(Ink);
                    foreach (var paragraph in Paragraphs(ServiceLetter.Summary(r))) col.Item().Text(paragraph);

                    col.Item().PaddingTop(4).Text("Respectfully submitted.").FontColor(Muted);
                });

                page.Footer().AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                    t.Span("Page ");
                    t.CurrentPageNumber();
                    t.Span(" of ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    /// <summary>Splits edited text into paragraphs (a blank line starts a new one; a single line break stays inside the paragraph).</summary>
    private static IEnumerable<string> Paragraphs(string text) =>
        text.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void Row(IContainer c, LetterRow row) =>
        c.BorderTop(row.Level == 0 ? 0.5f : 0).BorderColor(Line).PaddingVertical(row.Level == 0 ? 3 : 1).PaddingLeft(row.Level * 14).Row(r =>
        {
            var color = row.Level == 0 ? Ink : Muted;
            var label = r.RelativeItem().Text(row.Label).FontColor(color);
            var value = r.ConstantItem(110).AlignRight().Text(row.Value).FontColor(color);
            if (row.Strong) { label.SemiBold(); value.SemiBold(); }
        });
}
