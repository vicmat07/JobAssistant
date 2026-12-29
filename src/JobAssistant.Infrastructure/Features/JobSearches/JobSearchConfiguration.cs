using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.Profiles;
using JobAssistant.Infrastructure.Features.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.JobSearches;

internal class JobSearchConfiguration : IEntityTypeConfiguration<JobSearch>
{
    public void Configure(EntityTypeBuilder<JobSearch> builder)
    {
        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Query)
            .HasMaxLength(100);

        builder.Property(x => x.Region)
            .HasMaxLength(100);

        builder.HasIndex(x => new { x.IsActive, x.NextRunAt });

        builder.BelongsToUser();

        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
