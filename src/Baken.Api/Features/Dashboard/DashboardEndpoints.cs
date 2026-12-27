using Baken.Api.Features.Assessments;
using Baken.Api.Features.Incidents;
using Baken.Api.Features.Suppliers;
using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Domain.Improvements;
using Baken.Domain.Incidents;
using Baken.Domain.Suppliers;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Dashboard;

/// <summary>The figures for the start page: what needs attention today.</summary>
public static class DashboardEndpoints
{
    public sealed record AssessmentFigures(decimal Total, decimal Target, bool Passes, int FailingKeyMeasures, int AnsweredCount, int ControlCount);

    public sealed record DashboardResponse(
        IReadOnlyList<IncidentSummary> OpenIncidents,
        AssessmentFigures? Assessment,
        int OpenActions,
        int LateActions,
        int SupplierCount,
        int HighRiskSuppliers,
        int UnratedSuppliers);

    public static void MapDashboard(this IEndpointRouteBuilder api) =>
        api.MapGet("/dashboard", Get).WithTags("Dashboard").RequireAuthorization(Policies.Read);

    internal static async Task<DashboardResponse> Get(
        BakenDbContext db, SupplierOverview supplierOverview, TimeProvider clock, CancellationToken cancellationToken)
    {
        var incidents = await LoadOpenIncidentsAsync(db, clock.GetUtcNow(), cancellationToken);
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        var actions = await db.Actions.AsNoTracking().Where(action => action.Status != ActionStatus.Done).ToListAsync(cancellationToken);
        var suppliers = await supplierOverview.LoadAsync(cancellationToken);
        var today = clock.Today();

        return new DashboardResponse(
            incidents,
            assessment is null ? null : ToFigures(assessment),
            actions.Count,
            actions.Count(action => action.IsLate(today)),
            suppliers.Count,
            suppliers.Count(supplier => supplier.Risk == RiskLevel.High),
            suppliers.Count(supplier => supplier.Risk == RiskLevel.Unknown));
    }

    /// <summary>Nearest deadline first; incidents without a deadline go last.</summary>
    private static async Task<IReadOnlyList<IncidentSummary>> LoadOpenIncidentsAsync(
        BakenDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var incidents = await db.Incidents.AsNoTracking()
            .Include(incident => incident.Reports)
            .Where(incident => incident.Status != IncidentStatus.Closed)
            .ToListAsync(cancellationToken);

        return [.. incidents
            .Select(incident => IncidentSummary.From(incident, now))
            .OrderBy(incident => incident.NextDeadline?.DueAt ?? DateTimeOffset.MaxValue)];
    }

    private static AssessmentFigures ToFigures(Assessment assessment)
    {
        var catalogue = CyFunCatalogue.Basic2025;
        var result = AssessmentResult.Calculate(catalogue, assessment);
        return new AssessmentFigures(
            Math.Round(result.Total, 2), catalogue.TotalTarget, result.Passes, result.FailingKeyMeasures.Count(), result.AnsweredCount, result.ControlCount);
    }
}
