using System.Reflection;
using Baken.Domain.Assessments;
using Baken.Domain.Common;
using Baken.Domain.Evidence;
using Baken.Domain.Improvements;
using Baken.Domain.Incidents;
using Baken.Domain.Organisations;
using Baken.Domain.Suppliers;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Baken.Infrastructure.Persistence;

/// <summary>
/// The one database of Baken. Tenants are kept apart twice: by the query filters below, and by
/// row-level security in SQL Server for any query that would slip past them.
/// </summary>
public sealed class BakenDbContext(DbContextOptions<BakenDbContext> options, ICurrentUser user) : DbContext(options)
{
    private const int EnumLength = 40;

    private static readonly MethodInfo FilterByTenantMethod =
        typeof(BakenDbContext).GetMethod(nameof(FilterByTenant), BindingFlags.Instance | BindingFlags.NonPublic)!;

    public DbSet<Organisation> Organisations => Set<Organisation>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<ImprovementAction> Actions => Set<ImprovementAction>();
    public DbSet<EvidenceFile> Evidence => Set<EvidenceFile>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierQuestionnaire> Questionnaires => Set<SupplierQuestionnaire>();
    public DbSet<AuditEntry> AuditTrail => Set<AuditEntry>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    /// <summary>Read each time a query runs. Without a tenant it is null, which matches no row at all.</summary>
    private Guid? CurrentTenantId => user.TenantId;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Names survive reordering the enum and make the tables readable for an auditor.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(EnumLength);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BakenDbContext).Assembly);
        foreach (var entityType in FindTenantEntities(modelBuilder))
        {
            ConfigureKey(modelBuilder, entityType);
            FilterByTenantMethod.MakeGenericMethod(entityType).Invoke(this, [modelBuilder]);
        }

        modelBuilder.Entity<AuditEntry>().HasQueryFilter(entry => entry.TenantId == CurrentTenantId);
    }

    private static List<Type> FindTenantEntities(ModelBuilder modelBuilder) =>
        modelBuilder.Model.GetEntityTypes()
            .Select(type => type.ClrType)
            .Where(type => type.IsAssignableTo(typeof(Entity)))
            .ToList();

    /// <summary>
    /// The entities create their own ids. Without this, EF Core takes a child that already has an id
    /// for an existing row and sends an UPDATE instead of an INSERT.
    /// </summary>
    private static void ConfigureKey(ModelBuilder modelBuilder, Type entityType) =>
        modelBuilder.Entity(entityType).Property(nameof(Entity.Id)).ValueGeneratedNever();

    /// <summary>Applied to every <see cref="Entity"/> by reflection, so a new table can't be left without a filter.</summary>
    private void FilterByTenant<TEntity>(ModelBuilder modelBuilder)
        where TEntity : Entity =>
        modelBuilder.Entity<TEntity>().HasQueryFilter(entity => entity.TenantId == CurrentTenantId);
}
