using Baken.Domain.Incidents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Persistence.Configurations;

internal sealed class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents");
        builder.Ignore(incident => incident.DomainEvents);
        builder.HasIndex(incident => new { incident.TenantId, incident.Reference }).IsUnique();

        builder.Property(incident => incident.Reference).HasMaxLength(20);
        builder.Property(incident => incident.Title).HasMaxLength(200);
        builder.Property(incident => incident.AffectedServices).HasMaxLength(500);
        builder.Property(incident => incident.RegisteredBy).HasMaxLength(200);

        // The impact facts are always read and written together, so they share one JSON column.
        builder.ComplexProperty(incident => incident.Impact, impact => impact.ToJson());

        // Two people often work on the same incident: the second one to save gets a conflict instead of overwriting the first.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.HasMany(incident => incident.Reports).WithOne().HasForeignKey(report => report.IncidentId);
        builder.HasMany(incident => incident.Notes).WithOne().HasForeignKey(note => note.IncidentId);
        builder.HasMany(incident => incident.Reminders).WithOne().HasForeignKey(reminder => reminder.IncidentId);
    }
}

internal sealed class IncidentReportConfiguration : IEntityTypeConfiguration<IncidentReport>
{
    public void Configure(EntityTypeBuilder<IncidentReport> builder)
    {
        builder.ToTable("IncidentReports");
        builder.Property(report => report.AuthorityReference).HasMaxLength(100);
        builder.Property(report => report.SubmittedBy).HasMaxLength(200);

        // The aggregate checks this too, but two people pressing "save" at the same moment both pass that check.
        builder.HasIndex(report => new { report.IncidentId, report.Stage })
            .IsUnique()
            .HasFilter("[Stage] IN ('EarlyWarning', 'IncidentNotification', 'FinalReport')");
    }
}

internal sealed class IncidentNoteConfiguration : IEntityTypeConfiguration<IncidentNote>
{
    public void Configure(EntityTypeBuilder<IncidentNote> builder)
    {
        builder.ToTable("IncidentNotes");
        builder.Property(note => note.Author).HasMaxLength(200);
    }
}

internal sealed class SentReminderConfiguration : IEntityTypeConfiguration<SentReminder>
{
    public void Configure(EntityTypeBuilder<SentReminder> builder)
    {
        builder.ToTable("SentReminders");
        builder.HasIndex(reminder => new { reminder.IncidentId, reminder.Stage, reminder.Kind }).IsUnique();
    }
}
