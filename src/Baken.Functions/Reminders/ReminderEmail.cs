using System.Globalization;
using Baken.Contracts;
using Baken.Functions.Email;

namespace Baken.Functions.Reminders;

/// <summary>Writes the reminder in the language of the company: Dutch, French or English.</summary>
public static class ReminderEmail
{
    private const string ReportingPortal = "https://notif.safeonweb.be";

    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    public static EmailMessage Write(NextReminder reminder, string link) => reminder.Language switch
    {
        "Dutch" => WriteDutch(reminder, link),
        "French" => WriteFrench(reminder, link),
        _ => WriteEnglish(reminder, link),
    };

    private static EmailMessage WriteDutch(NextReminder reminder, string link)
    {
        var report = reminder.Stage switch
        {
            "EarlyWarning" => "vroegtijdige waarschuwing",
            "IncidentNotification" => "incidentmelding",
            "ProgressReport" => "voortgangsverslag",
            _ => "eindverslag",
        };
        var due = FormatDue(reminder, "nl-BE");
        var opening = reminder.Kind == "Overdue"
            ? $"De termijn voor het volgende verslag is verstreken op {due}: {report}. Dien het zo snel mogelijk in."
            : $"Het volgende verslag moet uiterlijk op {due} bij het CCB zijn: {report}.";

        return new EmailMessage(
            $"{Prefix(reminder, "TE LAAT", "DRINGEND")}{reminder.IncidentReference}: {report} vóór {due}",
            $"""
            {opening}

            Incident: {reminder.IncidentReference}, {reminder.IncidentTitle}
            Dossier: {link}
            Melden: {ReportingPortal}

            Registreer het verslag daarna in Baken, dan stoppen deze herinneringen.
            """);
    }

    private static EmailMessage WriteFrench(NextReminder reminder, string link)
    {
        var report = reminder.Stage switch
        {
            "EarlyWarning" => "alerte précoce",
            "IncidentNotification" => "notification d'incident",
            "ProgressReport" => "rapport d'avancement",
            _ => "rapport final",
        };
        var due = FormatDue(reminder, "fr-BE");
        var opening = reminder.Kind == "Overdue"
            ? $"Le délai pour le rapport suivant a expiré le {due} : {report}. Envoyez-le dès que possible."
            : $"Le rapport suivant doit parvenir au CCB au plus tard le {due} : {report}.";

        return new EmailMessage(
            $"{Prefix(reminder, "EN RETARD", "URGENT")}{reminder.IncidentReference} : {report} avant le {due}",
            $"""
            {opening}

            Incident : {reminder.IncidentReference}, {reminder.IncidentTitle}
            Dossier : {link}
            Notifier : {ReportingPortal}

            Enregistrez ensuite le rapport dans Baken pour arrêter ces rappels.
            """);
    }

    private static EmailMessage WriteEnglish(NextReminder reminder, string link)
    {
        var report = reminder.Stage switch
        {
            "EarlyWarning" => "early warning",
            "IncidentNotification" => "incident notification",
            "ProgressReport" => "progress report",
            _ => "final report",
        };
        var due = FormatDue(reminder, "en-GB");
        var opening = reminder.Kind == "Overdue"
            ? $"The deadline for the following report passed on {due}: {report}. Send it as soon as possible."
            : $"The following report has to reach the CCB by {due}: {report}.";

        return new EmailMessage(
            $"{Prefix(reminder, "OVERDUE", "URGENT")}{reminder.IncidentReference}: {report} due {due}",
            $"""
            {opening}

            Incident: {reminder.IncidentReference}, {reminder.IncidentTitle}
            File: {link}
            Report at: {ReportingPortal}

            Record the report in Baken afterwards to stop these reminders.
            """);
    }

    private static string Prefix(NextReminder reminder, string overdue, string urgent) => reminder.Kind switch
    {
        "Overdue" => $"[{overdue}] ",
        "Urgent" => $"[{urgent}] ",
        _ => string.Empty,
    };

    private static string FormatDue(NextReminder reminder, string culture) =>
        TimeZoneInfo.ConvertTime(reminder.DueAt, Brussels).ToString("d MMMM yyyy HH:mm", CultureInfo.GetCultureInfo(culture));
}
