using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Baken.Infrastructure.Persistence;

/// <summary>Hands out incident references: INC-2026-0001, INC-2026-0002 and so on, per company and per year.</summary>
public sealed class IncidentNumbering(BakenDbContext db)
{
    /// <summary>
    /// Takes the next number in one atomic statement, so two simultaneous registrations never get the same one.
    /// If saving the incident fails afterwards its number is skipped, which is fine: unlike invoices, incidents may have gaps.
    /// </summary>
    public async Task<string> NextReferenceAsync(Guid tenantId, int year, CancellationToken cancellationToken)
    {
        var numbers = await db.Database
            .SqlQuery<int>($"""
                MERGE dbo.IncidentCounters WITH (HOLDLOCK) AS counter
                USING (SELECT {tenantId} AS TenantId, {year} AS [Year]) AS wanted
                    ON counter.TenantId = wanted.TenantId AND counter.[Year] = wanted.[Year]
                WHEN MATCHED THEN UPDATE SET LastNumber = counter.LastNumber + 1
                WHEN NOT MATCHED THEN INSERT (TenantId, [Year], LastNumber) VALUES (wanted.TenantId, wanted.[Year], 1)
                OUTPUT inserted.LastNumber AS [Value];
                """)
            .ToListAsync(cancellationToken);

        return string.Create(CultureInfo.InvariantCulture, $"INC-{year}-{numbers.Single():0000}");
    }
}

/// <summary>Row of the counter table. Only <see cref="IncidentNumbering"/> touches it.</summary>
public sealed class IncidentCounter
{
    public Guid TenantId { get; init; }
    public int Year { get; init; }
    public int LastNumber { get; init; }
}

internal sealed class IncidentCounterConfiguration : IEntityTypeConfiguration<IncidentCounter>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<IncidentCounter> builder)
    {
        builder.ToTable("IncidentCounters");
        builder.HasKey(counter => new { counter.TenantId, counter.Year });
    }
}
