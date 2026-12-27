using Baken.Domain.Assessments;
using Baken.Domain.Evidence;
using Baken.Domain.Improvements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baken.Infrastructure.Persistence.Configurations;

internal sealed class AssessmentConfiguration : IEntityTypeConfiguration<Assessment>
{
    public void Configure(EntityTypeBuilder<Assessment> builder)
    {
        builder.ToTable("Assessments");
        builder.Ignore(assessment => assessment.DomainEvents);
        builder.Property(assessment => assessment.StartedBy).HasMaxLength(200);
        builder.HasMany(assessment => assessment.Answers).WithOne().HasForeignKey(answer => answer.AssessmentId);

        // The database itself makes sure there is only one assessment in progress, also when two people click "start" together.
        builder.HasIndex(assessment => assessment.TenantId).IsUnique().HasFilter("[CompletedAt] IS NULL");
    }
}

internal sealed class ControlAnswerConfiguration : IEntityTypeConfiguration<ControlAnswer>
{
    public void Configure(EntityTypeBuilder<ControlAnswer> builder)
    {
        builder.ToTable("ControlAnswers");
        builder.Property(answer => answer.ControlCode).HasMaxLength(20);
        builder.Property(answer => answer.AnsweredBy).HasMaxLength(200);
        builder.HasIndex(answer => new { answer.AssessmentId, answer.ControlCode }).IsUnique();
    }
}

internal sealed class ImprovementActionConfiguration : IEntityTypeConfiguration<ImprovementAction>
{
    public void Configure(EntityTypeBuilder<ImprovementAction> builder)
    {
        builder.ToTable("ImprovementActions");
        builder.Ignore(action => action.DomainEvents);
        builder.Property(action => action.ControlCode).HasMaxLength(20);
        builder.Property(action => action.Title).HasMaxLength(300);
        builder.Property(action => action.Owner).HasMaxLength(200);
        builder.HasIndex(action => new { action.TenantId, action.DueOn });
    }
}

internal sealed class EvidenceFileConfiguration : IEntityTypeConfiguration<EvidenceFile>
{
    public void Configure(EntityTypeBuilder<EvidenceFile> builder)
    {
        builder.ToTable("EvidenceFiles");
        builder.Ignore(file => file.DomainEvents);
        builder.Ignore(file => file.BlobName);
        builder.Property(file => file.ControlCode).HasMaxLength(20);
        builder.Property(file => file.FileName).HasMaxLength(200);
        builder.Property(file => file.ContentType).HasMaxLength(100);
        builder.Property(file => file.Sha256).HasMaxLength(64);
        builder.Property(file => file.UploadedBy).HasMaxLength(200);
        builder.HasIndex(file => new { file.TenantId, file.ControlCode });
    }
}
