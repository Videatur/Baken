namespace Baken.Domain.Common;

/// <summary>Input clean-up shared by the entities.</summary>
internal static class Text
{
    /// <summary>Trims <paramref name="value"/>, or refuses it with <paramref name="message"/> when it is empty.</summary>
    public static string Require(string? value, string message) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException(message) : value.Trim();

    /// <summary>Trims <paramref name="value"/> and turns blank text into null.</summary>
    public static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
