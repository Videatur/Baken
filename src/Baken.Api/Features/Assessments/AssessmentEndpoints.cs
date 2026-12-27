using Baken.Api.Security;

namespace Baken.Api.Features.Assessments;

/// <summary>Everything under <c>/api/assessments</c> and <c>/api/evidence</c>.</summary>
public static class AssessmentEndpoints
{
    public static void MapAssessments(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/assessments").WithTags("Self-assessment");
        GetCurrentAssessment.Map(group.MapGroup("").RequireAuthorization(Policies.Read));

        var managing = group.MapGroup("").RequireAuthorization(Policies.ManageCompliance);
        StartAssessment.Map(managing);
        AnswerControl.Map(managing);
        CompleteAssessment.Map(managing);

        var evidence = api.MapGroup("/evidence").WithTags("Evidence");
        ListEvidence.Map(evidence.MapGroup("").RequireAuthorization(Policies.Read));
        DownloadEvidence.Map(evidence.MapGroup("").RequireAuthorization(Policies.Read));
        UploadEvidence.Map(evidence.MapGroup("").RequireAuthorization(Policies.ManageCompliance));
    }
}
