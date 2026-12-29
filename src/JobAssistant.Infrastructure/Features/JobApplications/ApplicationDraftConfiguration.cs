using JobAssistant.Domain.JobApplications;
using JobAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.JobApplications;

internal class ApplicationDraftConfiguration : IEntityTypeConfiguration<ApplicationDraft>
{
    public void Configure(EntityTypeBuilder<ApplicationDraft> builder)
    {
        builder.ToTable("ApplicationDrafts");

        builder.HasKey(x => x.Id)
            .IsClustered();

        // The domain assigns the id. Without this, EF takes a draft added to a tracked submission for an existing row.
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.Resume)
            .HasConversion(new JsonValueConverter<ResumeContent>());

        builder.Property(x => x.ValidationReport)
            .HasConversion(new JsonValueConverter<ValidationReport>());

        builder.Property(x => x.CoverLetter)
            .HasConversion(new JsonValueConverter<CoverLetterContent>());
    }
}
