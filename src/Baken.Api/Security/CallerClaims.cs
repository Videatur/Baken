using System.Security.Claims;

namespace Baken.Api.Security;

/// <summary>Reads the caller's identity from an Entra ID token.</summary>
public static class CallerClaims
{
    public const string TenantId = "tid";
    public const string ObjectId = "oid";
    public const string DisplayName = "name";

    // Depending on the token handler a claim keeps its short name or is mapped to a long one.
    private const string LongTenantId = "http://schemas.microsoft.com/identity/claims/tenantid";
    private const string LongObjectId = "http://schemas.microsoft.com/identity/claims/objectidentifier";

    public static Guid? FindTenantId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(TenantId) ?? user.FindFirstValue(LongTenantId), out var tenantId) ? tenantId : null;

    public static string? FindObjectId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ObjectId) ?? user.FindFirstValue(LongObjectId);

    public static string? FindDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(DisplayName) ?? user.FindFirstValue(ClaimTypes.Name);
}
