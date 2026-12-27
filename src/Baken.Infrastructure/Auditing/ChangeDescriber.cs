using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Baken.Domain.Common;
using Baken.Domain.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Baken.Infrastructure.Auditing;

/// <summary>Turns the changed fields of an entity into the JSON stored in the audit trail.</summary>
internal static class ChangeDescriber
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },

        // Keeps "é" readable. The result is only ever sent as JSON, never placed inside HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Technical columns that tell an auditor nothing, and the hash that guards a secret link.</summary>
    private static readonly HashSet<string> Skipped =
        [nameof(Entity.Id), nameof(Entity.TenantId), "RowVersion", nameof(SupplierQuestionnaire.TokenHash)];

    private sealed record Change(object? Old, object? New);

    public static string Describe(EntityEntry entry)
    {
        var fields = entry.Properties
            .Where(property => !Skipped.Contains(property.Metadata.Name))
            .Select(property => (Name: property.Metadata.Name.TrimStart('_'), Change: Compare(entry.State, property)));

        var groups = entry.ComplexProperties
            .Select(property => (property.Metadata.Name, Change: Compare(entry.State, property)));

        var changes = fields.Concat(groups)
            .Where(field => field.Change is not null)
            .ToDictionary(field => field.Name, field => field.Change);

        return JsonSerializer.Serialize(changes, JsonOptions);
    }

    /// <summary>Null when the field has nothing worth recording.</summary>
    private static Change? Compare(EntityState state, PropertyEntry property) => state switch
    {
        EntityState.Added => property.CurrentValue is null ? null : new Change(null, property.CurrentValue),
        EntityState.Deleted => new Change(property.OriginalValue, null),
        _ => property.IsModified ? new Change(property.OriginalValue, property.CurrentValue) : null,
    };

    /// <summary>A group of fields stored together, such as the impact of an incident. Its old value isn't kept as an object, so only the new one is recorded.</summary>
    private static Change? Compare(EntityState state, ComplexPropertyEntry property) =>
        state == EntityState.Modified && !property.IsModified ? null : new Change(null, property.CurrentValue);
}
