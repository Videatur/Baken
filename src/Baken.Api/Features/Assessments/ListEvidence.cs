using Baken.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Assessments;

public sealed record EvidenceResponse(
    Guid Id, string ControlCode, string FileName, int SizeInBytes, string Sha256, string UploadedBy, DateTimeOffset UploadedAt);

public static class ListEvidence
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    /// <summary>All evidence, or only that of one control.</summary>
    internal static async Task<IReadOnlyList<EvidenceResponse>> Handle(
        BakenDbContext db, string? controlCode, CancellationToken cancellationToken) =>
        await db.Evidence
            .Where(file => controlCode == null || file.ControlCode == controlCode)
            .OrderByDescending(file => file.UploadedAt)
            .Select(file => new EvidenceResponse(
                file.Id, file.ControlCode, file.FileName, file.SizeInBytes, file.Sha256, file.UploadedBy, file.UploadedAt))
            .ToListAsync(cancellationToken);
}
