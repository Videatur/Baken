using Baken.Api.Features.Incidents;
using Baken.Api.Security;
using Baken.Contracts;
using Baken.Domain.Common;
using Baken.Domain.Incidents;
using Baken.Domain.Organisations;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Automation;

/// <summary>
/// Called by the Azure Functions and by nobody else. The functions know when to act;
/// what has to happen is decided here, so the rules about deadlines exist only once.
/// </summary>
public static class AutomationEndpoints
{
    public static void MapAutomation(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/automation").WithTags("Automation").RequireAuthorization(Policies.Automate);
        group.MapGet("/tenants/{tenantId:guid}/incidents/{incidentId:guid}/next-reminder", GetNextReminder);
        group.MapPost("/tenants/{tenantId:guid}/incidents/{incidentId:guid}/reminders", RecordReminder);
        group.MapPost("/ledger-digests", SaveLedgerDigest);
    }

    internal static async Task<ReminderState> GetNextReminder(
        Guid tenantId, Guid incidentId, BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        ActForTenant(user, tenantId);
        var incident = await db.CompleteIncidents().AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        var organisation = await db.Organisations.AsNoTracking().FirstOrDefaultAsync(cancellationToken);

        if (incident is null or { Status: IncidentStatus.Closed } || organisation is null)
        {
            return new ReminderState(IsFinished: true, Next: null);
        }

        var planned = incident.NextReminder(clock.GetUtcNow());
        return new ReminderState(IsFinished: false, planned is null ? null : ToContract(planned, incident, organisation));
    }

    private static NextReminder ToContract(PlannedReminder reminder, Incident incident, Organisation organisation) => new(
        reminder.Stage.ToString(),
        reminder.Kind.ToString(),
        reminder.SendAt,
        reminder.DueAt,
        incident.Reference,
        incident.Title,
        organisation.SecurityContactEmail,
        organisation.Language.ToString());

    internal static Task<Results<NoContent, NotFound>> RecordReminder(
        Guid tenantId, Guid incidentId, ReminderSent sent, IncidentChange change, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        ActForTenant(user, tenantId);
        var stage = Parse<ReportStage>(sent.Stage);
        var kind = Parse<ReminderKind>(sent.Kind);
        return change.ApplyAsync(incidentId, incident => incident.RecordReminder(stage, kind, clock.GetUtcNow()), cancellationToken);
    }

    internal static async Task<NoContent> SaveLedgerDigest(AuditLedger ledger, CancellationToken cancellationToken)
    {
        await ledger.SaveDigestAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static void ActForTenant(CurrentUser user, Guid tenantId) => user.ActFor(tenantId, user.Id, "Reminder workflow");

    private static TEnum Parse<TEnum>(string value)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DomainException($"Unknown {typeof(TEnum).Name}: {value}.");
}
