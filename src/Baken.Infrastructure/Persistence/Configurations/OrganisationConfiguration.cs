using Baken.Domain.Organisations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Persistence.Configurations;

internal sealed class OrganisationConfiguration : IEntityTypeConfiguration<Organisation>
{
    public void Configure(EntityTypeBuilder<Organisation> builder)
    {
        builder.ToTable("Organisations");
        builder.Ignore(organisation => organisation.DomainEvents);
        builder.Property(organisation => organisation.Name).HasMaxLength(200);
        builder.Property(organisation => organisation.EnterpriseNumber).HasMaxLength(12);
        builder.Property(organisation => organisation.SecurityContactEmail).HasMaxLength(254);

        // One profile per company.
        builder.HasIndex(organisation => organisation.TenantId).IsUnique();
    }
}
