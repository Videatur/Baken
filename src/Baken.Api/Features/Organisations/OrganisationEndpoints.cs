using Baken.Api.Security;
using Baken.Domain.Organisations;
using Baken.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Organisations;

/// <summary>The company profile: read by every page, changed by the compliance officer.</summary>
public static class OrganisationEndpoints
{
    public static void MapOrganisation(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/organisation").WithTags("Organisation");
        group.MapGet("/", Get).RequireAuthorization(Policies.Read);
        group.MapPut("/", Save).RequireAuthorization(Policies.ManageCompliance);
    }

    /// <summary>404 means the profile hasn't been filled in yet; the frontend then asks for it.</summary>
    internal static async Task<Results<Ok<OrganisationProfile>, NotFound>> Get(BakenDbContext db, CancellationToken cancellationToken)
    {
        var organisation = await db.Organisations.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return organisation is null ? TypedResults.NotFound() : TypedResults.Ok(ToProfile(organisation));
    }

    internal static async Task<Ok<OrganisationProfile>> Save(
        OrganisationProfile profile, BakenDbContext db, CurrentUser user, CancellationToken cancellationToken)
    {
        var organisation = await db.Organisations.FirstOrDefaultAsync(cancellationToken);
        if (organisation is null)
        {
            organisation = Organisation.Create(user.RequireTenantId(), profile);
            db.Organisations.Add(organisation);
        }
        else
        {
            organisation.Update(profile);
        }

        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(ToProfile(organisation));
    }

    private static OrganisationProfile ToProfile(Organisation organisation) => new(
        organisation.Name,
        organisation.EnterpriseNumber,
        organisation.Category,
        organisation.IsTrustServiceProvider,
        organisation.AnnualTurnoverEur,
        organisation.SecurityContactEmail,
        organisation.Language);
}
