using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.Profiles;
using JobAssistant.Infrastructure.Features.Accounts;
using JobAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.JobApplications;

internal class ApplicationSubmissionConfiguration : IEntityTypeConfiguration<ApplicationSubmission>
{
    public void Configure(EntityTypeBuilder<ApplicationSubmission> builder)
    {
        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            // Two requests cannot both decide on the same submission.
            .IsConcurrencyToken();

        builder.Property(x => x.SourceJobId)
            .HasMaxLength(200);

        builder.HasIndex(x => new { x.CandidateProfileId, x.SourceJobId });

        builder.HasIndex(x => x.Status);

        builder.Property(x => x.JobInformation)
            .HasConversion(new JsonValueConverter<JobInformation>());

        builder.Property(x => x.FitReport)
            .HasConversion(new JsonValueConverter<FitReport?>());

        builder.BelongsToUser();

        builder.HasOne<JobSearch>()
            .WithMany()
            .HasForeignKey(x => x.JobSearchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Drafts)
            .WithOne()
            .HasForeignKey("ApplicationSubmissionId")
            .IsRequired();
    }
}
