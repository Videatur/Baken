using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Baken.Reporting;

/// <summary>Colours and building blocks shared by the sections, so they all look the same.</summary>
internal static class ReportStyle
{
    public const string Accent = "#0F4C5C";
    public const string Muted = "#5B6770";
    public const string Good = "#1E7B4F";
    public const string Bad = "#B3261E";
    private const string Line = "#D5DBDF";

    public static void Heading(this ColumnDescriptor column, string text) =>
        column.Item().PaddingTop(14).PaddingBottom(4).Text(text).FontSize(14).SemiBold().FontColor(Accent);

    public static void Note(this ColumnDescriptor column, string text) =>
        column.Item().PaddingBottom(4).Text(text).FontColor(Muted);

    public static void HeaderCells(this TableDescriptor table, params string[] titles) =>
        table.Header(header =>
        {
            foreach (var title in titles)
            {
                header.Cell().BorderBottom(1).BorderColor(Accent).PaddingVertical(3).PaddingRight(6).Text(title).SemiBold();
            }
        });

    public static void Cell(this TableDescriptor table, string text, string? color = null) =>
        table.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(3).PaddingRight(6)
            .Text(text).FontColor(color ?? Colors.Black);
}
