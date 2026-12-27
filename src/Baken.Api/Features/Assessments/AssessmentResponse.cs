using Baken.Domain.Assessments;

namespace Baken.Api.Features.Assessments;

public sealed record AnswerResponse(
    bool IsApplicable, int? Documentation, int? Implementation, string? Notes, string AnsweredBy, DateTimeOffset AnsweredAt);

public sealed record ControlResponse(
    string Code, string Title, string EvidenceHint, bool KeyMeasure, bool MeetsTarget, AnswerResponse? Answer);

public sealed record CategoryResponse(string Code, string Function, string Name, decimal Score, IReadOnlyList<ControlResponse> Controls);

/// <summary>The whole assessment with its scores. It is small enough (34 controls) to send in one go.</summary>
public sealed record AssessmentResponse(
    string Framework,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    decimal Total,
    decimal Target,
    bool Passes,
    int AnsweredCount,
    int ControlCount,
    IReadOnlyList<CategoryResponse> Categories)
{
    public static AssessmentResponse From(Assessment assessment, CyFunCatalogue catalogue)
    {
        var result = AssessmentResult.Calculate(catalogue, assessment);
        return new AssessmentResponse(
            catalogue.Name,
            assessment.StartedAt,
            assessment.CompletedAt,
            Math.Round(result.Total, 2),
            catalogue.TotalTarget,
            result.Passes,
            result.AnsweredCount,
            result.ControlCount,
            [.. result.Categories.Select(ToResponse)]);
    }

    private static CategoryResponse ToResponse(CategoryResult result) => new(
        result.Category.Code,
        result.Category.Function,
        result.Category.Name,
        Math.Round(result.Score.Overall, 2),
        [.. result.Controls.Select(ToResponse)]);

    private static ControlResponse ToResponse(ControlResult result) => new(
        result.Control.Code,
        result.Control.Title,
        result.Control.EvidenceHint,
        result.Control.KeyMeasure,
        result.MeetsTarget,
        result.Answer is { } answer ? ToResponse(answer) : null);

    private static AnswerResponse ToResponse(ControlAnswer answer) => new(
        answer.IsApplicable, answer.Documentation, answer.Implementation, answer.Notes, answer.AnsweredBy, answer.AnsweredAt);
}
