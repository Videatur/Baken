using Microsoft.AspNetCore.Authorization;

namespace Baken.Api.Security;

/// <summary>What a caller may do, in terms of <see cref="Roles"/>. Endpoints name a policy and never list roles themselves.</summary>
public static class Policies
{
    public const string Read = nameof(Read);
    public const string HandleIncidents = nameof(HandleIncidents);
    public const string ManageCompliance = nameof(ManageCompliance);
    public const string Audit = nameof(Audit);
    public const string Automate = nameof(Automate);

    public static void Register(AuthorizationOptions options)
    {
        options.AddPolicy(Read, policy => policy.RequireRole(Roles.Officer, Roles.Responder, Roles.Auditor));
        options.AddPolicy(HandleIncidents, policy => policy.RequireRole(Roles.Officer, Roles.Responder));
        options.AddPolicy(ManageCompliance, policy => policy.RequireRole(Roles.Officer));
        options.AddPolicy(Audit, policy => policy.RequireRole(Roles.Officer, Roles.Auditor));
        options.AddPolicy(Automate, policy => policy.RequireRole(Roles.Automation));

        // An endpoint that forgets to name a policy is closed, not open.
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    }
}
