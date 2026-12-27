using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Baken.Api.Security;

/// <summary>
/// Signs every request in as a demo user, so Baken runs on a laptop without an Entra ID tenant. The frontend
/// picks the role with a header, to show what an auditor or an IT partner sees.
/// <see cref="AuthenticationExtensions"/> refuses to enable this outside Development.
/// </summary>
public sealed class DemoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Demo";
    public const string RoleHeader = "X-Demo-Role";
    public const string TenantHeader = "X-Demo-Tenant";

    private const string DemoTenantId = "00000000-0000-0000-0000-00000000d3e0";

    private static readonly Dictionary<string, string> NamesByRole = new()
    {
        [Roles.Officer] = "An Peeters",
        [Roles.Responder] = "Karim Benali",
        [Roles.Auditor] = "Sophie Lambert",
        [Roles.Automation] = "Reminder workflow",
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = HeaderOr(RoleHeader, Roles.Officer);
        if (!NamesByRole.TryGetValue(role, out var name))
        {
            return Task.FromResult(AuthenticateResult.Fail($"Unknown demo role {role}."));
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(CallerClaims.TenantId, HeaderOr(TenantHeader, DemoTenantId)),
                new Claim(CallerClaims.ObjectId, $"demo-{role}"),
                new Claim(CallerClaims.DisplayName, name),
                new Claim(ClaimTypes.Role, role),
            ],
            SchemeName);

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    private string HeaderOr(string header, string fallback) =>
        Request.Headers[header].FirstOrDefault() is { Length: > 0 } value ? value : fallback;
}
