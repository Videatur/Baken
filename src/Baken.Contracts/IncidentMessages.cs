namespace Baken.Contracts;

/// <summary>Names of the storage queues between the API and the functions.</summary>
public static class Queues
{
    public const string IncidentDeadlines = "incident-deadlines";
}

/// <summary>
/// Sent by the API whenever the next deadline of an incident may have changed. It carries no data on
/// purpose: the workflow asks the API for the current state, so messages may arrive late, twice or out of order.
/// </summary>
public sealed record IncidentDeadlinesMessage(Guid TenantId, Guid IncidentId);
