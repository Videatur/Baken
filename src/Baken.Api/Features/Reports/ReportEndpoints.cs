using Baken.Api.Features.Assessments;
using Baken.Api.Features.Suppliers;
using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Persistence;
using Baken.Reporting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

namespace Baken.Api.Features.Reports;

/// <summary>Serves the audit report as a PDF. The layout is in Baken.Reporting; here the data is collected.</summary>
public static class ReportEndpoints
{
    public static void MapReports(this IEndpointRouteBuilder api) =>
        api.MapGet("/reports/audit", Get).WithTags("Reports").RequireAuthorization(Policies.Audit);

    internal static async Task<FileContentHttpResult> Get(
        BakenDbContext db,
        SupplierOverview suppliers,
        AuditLedger ledger,
        CurrentUser user,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var organisation = await db.Organisations.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("Fill in the company profile first: the report needs the company's name.");

        var report = new AuditReport(
            organisation,
            clock.GetUtcNow(),
            user.Name,
            await LoadAssessmentAsync(db, cancellationToken),
            await db.Actions.AsNoTracking().OrderBy(action => action.DueOn).ToListAsync(cancellationToken),
            await db.Incidents.AsNoTracking().Include(i => i.Reports).OrderByDescending(i => i.DetectedAt).ToListAsync(cancellationToken),
            [.. (await suppliers.LoadAsync(cancellationToken)).Select(ToLine)],
            ToLine(await ledger.VerifyAsync(cancellationToken)));

        var fileName = $"nis2-report-{clock.Today():yyyy-MM-dd}.pdf";
        return TypedResults.File(new AuditReportDocument(report).GeneratePdf(), "application/pdf", fileName);
    }

    private static async Task<AssessmentSection?> LoadAssessmentAsync(BakenDbContext db, CancellationToken cancellationToken)
    {
        var assessment = await db.FindLatestAssessmentAsync(cancellationToken);
        if (assessment is null)
        {
            return null;
        }

        var evidenceCounts = await db.Evidence
            .GroupBy(file => file.ControlCode)
            .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);

        var catalogue = CyFunCatalogue.Basic2025;
        return new AssessmentSection(
            catalogue.Name, catalogue.TotalTarget, assessment.CompletedAt, AssessmentResult.Calculate(catalogue, assessment), evidenceCounts);
    }

    private static SupplierLine ToLine(AssessedSupplier assessed) => new(
        assessed.Supplier.Name, assessed.Supplier.Service, assessed.Supplier.Criticality, assessed.Score, assessed.Risk);

    private static LedgerLine ToLine(LedgerVerification verification) =>
        new(verification.IsIntact, verification.DigestsChecked, verification.LatestDigestAt);
}
