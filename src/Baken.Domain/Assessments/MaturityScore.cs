namespace Baken.Domain.Assessments;

/// <summary>Documentation and implementation maturity of a control, or the average over several of them.</summary>
public readonly record struct MaturityScore(decimal Documentation, decimal Implementation)
{
    /// <summary>The number that is compared with the target.</summary>
    public decimal Overall => (Documentation + Implementation) / 2;

    /// <summary>Averages both dimensions separately, as the CCB's own tool does.</summary>
    public static MaturityScore Average(IEnumerable<MaturityScore> scores)
    {
        var list = scores.ToList();
        return new MaturityScore(list.Average(score => score.Documentation), list.Average(score => score.Implementation));
    }
}
