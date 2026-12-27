using Baken.Api.Security;

namespace Baken.Api.Features.Incidents;

/// <summary>Everything under <c>/api/incidents</c>. Each use case lives in its own file.</summary>
public static class IncidentEndpoints
{
    public static void MapIncidents(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/incidents").WithTags("Incidents");

        var reading = group.MapGroup("").RequireAuthorization(Policies.Read);
        ListIncidents.Map(reading);
        GetIncident.Map(reading);

        var handling = group.MapGroup("").RequireAuthorization(Policies.HandleIncidents);
        RegisterIncident.Map(handling);
        UpdateImpact.Map(handling);
        DecideSignificance.Map(handling);
        RecordReport.Map(handling);
        AddNote.Map(handling);
        ResolveIncident.Map(handling);
        CloseIncident.Map(handling);
    }
}
