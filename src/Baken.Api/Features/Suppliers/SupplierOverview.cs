using Baken.Domain.Suppliers;
using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Suppliers;

/// <param name="Score">Score of the last answered questionnaire, which may be older than the latest one sent.</param>
public sealed record AssessedSupplier(Supplier Supplier, SupplierQuestionnaire? LatestQuestionnaire, int? Score)
{
    public RiskLevel Risk => SupplierRisk.Assess(Supplier.Criticality, Score);
}

/// <summary>Combines suppliers with their questionnaires. Used by the supplier page, the dashboard and the audit report.</summary>
public sealed class SupplierOverview(BakenDbContext db)
{
    public async Task<IReadOnlyList<AssessedSupplier>> LoadAsync(CancellationToken cancellationToken)
    {
        var suppliers = await db.Suppliers.AsNoTracking().OrderBy(supplier => supplier.Name).ToListAsync(cancellationToken);
        var questionnaires = await db.Questionnaires.AsNoTracking().ToListAsync(cancellationToken);
        var bySupplier = questionnaires.ToLookup(questionnaire => questionnaire.SupplierId);

        return [.. suppliers.Select(supplier => Assess(supplier, bySupplier[supplier.Id]))];
    }

    private static AssessedSupplier Assess(Supplier supplier, IEnumerable<SupplierQuestionnaire> questionnaires)
    {
        var newestFirst = questionnaires.OrderByDescending(questionnaire => questionnaire.SentAt).ToList();
        var lastScore = newestFirst.FirstOrDefault(questionnaire => questionnaire.Score is not null)?.Score;
        return new AssessedSupplier(supplier, newestFirst.FirstOrDefault(), lastScore);
    }
}
