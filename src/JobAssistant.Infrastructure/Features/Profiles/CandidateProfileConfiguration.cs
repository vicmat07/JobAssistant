using JobAssistant.Domain.Profiles;
using JobAssistant.Infrastructure.Features.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.Profiles;

internal class CandidateProfileConfiguration : IEntityTypeConfiguration<CandidateProfile>
{
    public void Configure(EntityTypeBuilder<CandidateProfile> builder)
    {
        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
            .HasMaxLength(200);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.Email)
            .HasMaxLength(254);

        builder.Property(x => x.Phone)
            .HasMaxLength(50);

        builder.Property(x => x.Location)
            .HasMaxLength(200);
        
        builder.BelongsToUser();

        builder.HasMany(p => p.ExperienceItems)
            .WithOne()
            .HasForeignKey("CandidateProfileId")
            .IsRequired();

        builder.HasMany(p => p.Languages)
            .WithOne()
            .HasForeignKey("CandidateProfileId")
            .IsRequired();

        builder.HasMany(p => p.EducationItems)
            .WithOne()
            .HasForeignKey("CandidateProfileId")
            .IsRequired();

        builder.OwnsMany(p => p.Skills, skills =>
        {
            skills.ToJson();
            skills.Property(x => x.Proficiency).HasConversion<string>();
        });
    }
}