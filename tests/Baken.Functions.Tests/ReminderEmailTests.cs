using Baken.Contracts;
using Baken.Functions.Reminders;

namespace Baken.Functions.Tests;

public class ReminderEmailTests
{
    [Theory]
    [InlineData("Dutch", "INC-2026-0007: vroegtijdige waarschuwing vóór 8 september 2026 12:00")]
    [InlineData("French", "INC-2026-0007 : alerte précoce avant le 8 septembre 2026 12:00")]
    [InlineData("English", "INC-2026-0007: early warning due 8 September 2026 12:00")]
    public void The_subject_names_the_report_and_the_deadline_in_brussels_time(string language, string expected) =>
        ReminderEmail.Write(TestReminder.Create(language: language), "https://baken.example").Subject.ShouldBe(expected);

    [Theory]
    [InlineData("Urgent", "[DRINGEND] ")]
    [InlineData("Overdue", "[TE LAAT] ")]
    public void Pressing_reminders_stand_out(string kind, string prefix) =>
        ReminderEmail.Write(TestReminder.Create(kind: kind), "https://baken.example").Subject.ShouldStartWith(prefix);

    [Fact]
    public void The_text_links_to_the_incident() =>
        ReminderEmail.Write(TestReminder.Create(), "https://baken.example/incidents/1").Body.ShouldContain("https://baken.example/incidents/1");
}

internal static class TestReminder
{
    /// <summary>An early warning that is due on 8 September 2026 at 12:00 in Brussels.</summary>
    public static NextReminder Create(string kind = "Halfway", string language = "Dutch")
    {
        var due = new DateTimeOffset(2026, 9, 8, 10, 0, 0, TimeSpan.Zero);
        return new NextReminder(
            "EarlyWarning", kind, due.AddHours(-12), due, "INC-2026-0007", "Bestanden versleuteld", "security@test.example", language);
    }
}
