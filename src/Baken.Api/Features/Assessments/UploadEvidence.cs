using Baken.Api.Security;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Domain.Evidence;
using Baken.Infrastructure.Persistence;
using Baken.Infrastructure.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Baken.Api.Features.Assessments;

public static class UploadEvidence
{
    /// <summary>Room for the file plus the multipart headers around it.</summary>
    private const int MaximumRequestSize = EvidenceFile.MaximumSizeInBytes + 64 * 1024;

    // Antiforgery tokens protect cookies. This API only accepts bearer tokens, which a foreign site can't send.
    public static void Map(RouteGroupBuilder group) => group
        .MapPost("/", Handle)
        .WithMetadata(new RequestSizeLimitAttribute(MaximumRequestSize))
        .DisableAntiforgery();

    internal static async Task<Created> Handle(
        [FromForm] string controlCode,
        IFormFile file,
        BakenDbContext db,
        EvidenceStore store,
        CurrentUser user,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var control = CyFunCatalogue.Basic2025.Find(controlCode);
        var content = await ReadAsync(file, cancellationToken);
        var evidence = EvidenceFile.Create(user.RequireTenantId(), control.Code, file.FileName, content, user.Name, clock.GetUtcNow());

        // The file goes first: if saving the record fails we keep an unused file, never a record without its file.
        await store.SaveAsync(evidence, content, cancellationToken);
        db.Evidence.Add(evidence);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Created($"/api/evidence/{evidence.Id}/content");
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > EvidenceFile.MaximumSizeInBytes)
        {
            throw new DomainException("A file can be at most 10 MB.");
        }

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}
