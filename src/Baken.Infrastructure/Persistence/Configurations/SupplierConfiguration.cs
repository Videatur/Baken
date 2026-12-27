using System.Text.Json;
using Baken.Domain.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Persistence.Configurations;

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.Ignore(supplier => supplier.DomainEvents);
        builder.Property(supplier => supplier.Name).HasMaxLength(200);
        builder.Property(supplier => supplier.Service).HasMaxLength(500);
        builder.Property(supplier => supplier.ContactEmail).HasMaxLength(254);
        builder.HasIndex(supplier => supplier.TenantId);
    }
}

internal sealed class SupplierQuestionnaireConfiguration : IEntityTypeConfiguration<SupplierQuestionnaire>
{
    public void Configure(EntityTypeBuilder<SupplierQuestionnaire> builder)
    {
        builder.ToTable("SupplierQuestionnaires");
        builder.Ignore(questionnaire => questionnaire.DomainEvents);
        builder.Ignore(questionnaire => questionnaire.Answers);
        builder.Property(questionnaire => questionnaire.TokenHash).HasMaxLength(64);
        builder.Property(questionnaire => questionnaire.RespondentName).HasMaxLength(200);
        builder.Property(questionnaire => questionnaire.Remarks).HasMaxLength(2000);
        builder.HasIndex(questionnaire => questionnaire.TokenHash).IsUnique();
        builder.HasOne<Supplier>().WithMany().HasForeignKey(questionnaire => questionnaire.SupplierId);

        // A small dictionary that is only read as a whole: one JSON column instead of a table with ten rows per supplier.
        builder.Property<Dictionary<string, SupplierAnswer>>("_answers")
            .HasColumnName("Answers")
            .HasConversion(
                answers => JsonSerializer.Serialize(answers, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<Dictionary<string, SupplierAnswer>>(json, JsonSerializerOptions.Default)!,
                new ValueComparer<Dictionary<string, SupplierAnswer>>(
                    (left, right) => ReferenceEquals(left, right),
                    answers => answers.GetHashCode(),
                    // The dictionary is replaced, never changed in place, so the snapshot can share it.
                    answers => answers));
    }
}
