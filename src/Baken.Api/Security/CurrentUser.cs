using System.Security.Claims;
using Baken.Infrastructure;

namespace Baken.Api.Security;

/// <summary>
/// The caller of the current request, normally taken from the token. Two kinds of callers have no
/// company in their token and say on whose behalf they work: the reminder workflow and suppliers with a secret link.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private const string SystemName = "Baken";
    private const int MaximumNameLength = 200;

    private Identity? _actingAs;

    private sealed record Identity(Guid TenantId, string Id, string Name);

    public Guid? TenantId => _actingAs?.TenantId ?? Principal?.FindTenantId();

    public string Id => _actingAs?.Id ?? Principal?.FindObjectId() ?? SystemName;

    public string Name => _actingAs?.Name ?? Principal?.FindDisplayName() ?? SystemName;

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    /// <summary>The tenant of a signed-in user. Endpoints behind a policy always have one.</summary>
    public Guid RequireTenantId() =>
        TenantId ?? throw new UnauthorizedAccessException("The caller's token carries no tenant id.");

    /// <summary>
    /// Works for <paramref name="tenantId"/> for the rest of this request. Must be called before the first
    /// query, because the tenant of a database connection can't be changed once it is set.
    /// </summary>
    public void ActFor(Guid tenantId, string id, string name) =>
        _actingAs = new Identity(tenantId, id, name.Length <= MaximumNameLength ? name : name[..MaximumNameLength]);
}
