using Baken.Api.Features.Assessments;
using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Domain.Improvements;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Actions;

/// <summary>The action plan that closes the gaps found by the self-assessment.</summary>
public static class ActionEndpoints
{
    public sealed record ActionResponse(
        Guid Id, string ControlCode, string Title, string? Owner, DateOnly DueOn, ActionStatus Status, bool IsLate);

    public sealed record UpdateRequest(string Title, string? Owner, DateOnly DueOn, ActionStatus Status);

    public sealed record PlanResponse(int Created);

    public static void MapActions(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/actions").WithTags("Action plan");
        group.MapGet("/", List).RequireAuthorization(Policies.Read);
        group.MapPost("/from-gaps", PlanFromGaps).RequireAuthorization(Policies.ManageCompliance);
        group.MapPut("/{id:guid}", Update).RequireAuthorization(Policies.ManageCompliance);
    }

    internal static async Task<IReadOnlyList<ActionResponse>> List(
        BakenDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var actions = await db.Actions.AsNoTracking().OrderBy(action => action.DueOn).ToListAsync(cancellationToken);
        var today = clock.Today();
        return [.. actions.Select(action => ToResponse(action, today))];
    }

    /// <summary>Creates an action for every control below target. Running it again only adds what is missing.</summary>
    internal static async Task<Results<Ok<PlanResponse>, NotFound>> PlanFromGaps(
        BakenDbContext db, CurrentUser user, TimeProvider clock, CancellationToken cancellationToken)
    {
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        if (assessment is null)
        {
            return TypedResults.NotFound();
        }

        var beingWorkedOn = await db.Actions
            .Where(action => action.Status != ActionStatus.Done)
            .Select(action => action.ControlCode)
            .ToHashSetAsync(cancellationToken);

        var result = AssessmentResult.Calculate(CyFunCatalogue.Basic2025, assessment);
        var actions = GapPlanner.Plan(user.RequireTenantId(), result, beingWorkedOn, clock.Today());

        db.Actions.AddRange(actions);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new PlanResponse(actions.Count));
    }

    internal static async Task<Results<Ok<ActionResponse>, NotFound>> Update(
        Guid id, UpdateRequest request, BakenDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var action = await db.Actions.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (action is null)
        {
            return TypedResults.NotFound();
        }

        var today = clock.Today();
        action.Reschedule(request.Title, request.Owner, request.DueOn);
        action.MoveTo(request.Status, today);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(ToResponse(action, today));
    }

    private static ActionResponse ToResponse(ImprovementAction action, DateOnly today) => new(
        action.Id, action.ControlCode, action.Title, action.Owner, action.DueOn, action.Status, action.IsLate(today));
}
