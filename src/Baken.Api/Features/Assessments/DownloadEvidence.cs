using Baken.Infrastructure.Persistence;
using Baken.Infrastructure.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Features.Assessments;

public static class DownloadEvidence
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}/content", Handle);

    /// <summary>Always sent as an attachment, so the browser saves the file instead of opening it on our domain.</summary>
    internal static async Task<Results<FileStreamHttpResult, NotFound>> Handle(
        Guid id, BakenDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        var file = await db.Evidence.AsNoTracking().FirstOrDefaultAsync(evidence => evidence.Id == id, cancellationToken);
        return file is null
            ? TypedResults.NotFound()
            : TypedResults.Stream(await store.OpenAsync(file, cancellationToken), file.ContentType, file.FileName);
    }
}
