using System.Text.Json;
using Baken.Domain.Common;

namespace Baken.Domain.Assessments;

/// <summary>
/// The controls of one assurance level of the CyberFundamentals framework, with the scores needed to pass it.
/// The controls are data (an embedded JSON file), so a new framework version doesn't touch the code.
/// </summary>
public sealed record CyFunCatalogue(
    string Id,
    string Name,
    decimal KeyMeasureTarget,
    decimal TotalTarget,
    decimal NotApplicableScore,
    IReadOnlyList<CyFunCategory> Categories)
{
    /// <summary>Assurance level Basic of CyFun 2025: 34 controls, 13 of them key measures.</summary>
    public static readonly CyFunCatalogue Basic2025 = Load("cyfun-2025-basic.json");

    private readonly Dictionary<string, CyFunControl> _controlsByCode =
        Categories.SelectMany(category => category.Controls).ToDictionary(control => control.Code);

    public IEnumerable<CyFunControl> Controls => _controlsByCode.Values;

    public CyFunControl Find(string code) =>
        _controlsByCode.TryGetValue(code, out var control)
            ? control
            : throw new DomainException($"{Name} has no control {code}.");

    private static CyFunCatalogue Load(string fileName)
    {
        var assembly = typeof(CyFunCatalogue).Assembly;
        using var stream = assembly.GetManifestResourceStream($"Baken.Domain.Assessments.Catalogues.{fileName}")
            ?? throw new InvalidOperationException($"The catalogue {fileName} is not embedded in the assembly.");

        return JsonSerializer.Deserialize<CyFunCatalogue>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException($"The catalogue {fileName} is empty.");
    }
}

/// <summary>A category such as PR.AA, inside one of the six functions (Govern, Identify, Protect...).</summary>
public sealed record CyFunCategory(string Code, string Function, string Name, IReadOnlyList<CyFunControl> Controls);

/// <param name="Code">Official code, for example PR.AA-03.2.</param>
/// <param name="Title">The requirement in plain words; the official text is in the CCB's booklet.</param>
/// <param name="EvidenceHint">What an auditor typically wants to see.</param>
public sealed record CyFunControl(string Code, string Title, string EvidenceHint, bool KeyMeasure = false)
{
    /// <summary>PR.AA-03.2 belongs to subcategory PR.AA-03; scores are first averaged at that level.</summary>
    public string Subcategory => Code[..Code.LastIndexOf('.')];
}
