using JobAssistant.Domain.ProfileImports;
using JobAssistant.Domain.Profiles;
using JobAssistant.Infrastructure.Features.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.ProfileImports;

internal class ProfileImportConfiguration : IEntityTypeConfiguration<ProfileImport>
{
    public void Configure(EntityTypeBuilder<ProfileImport> builder)
    {
        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.FileName)
            .HasMaxLength(255);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasIndex(x => x.Status);

        builder.BelongsToUser();

        // The import stays as a record when its draft is thrown away.
        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
