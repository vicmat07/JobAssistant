using JobAssistant.Domain.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Features.Profiles;

public class LanguageItemConfiguration : IEntityTypeConfiguration<LanguageItem>
{
    public void Configure(EntityTypeBuilder<LanguageItem> builder)
    {
        builder.ToTable("Languages");

        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        
        builder.Property(x => x.Language)
            .HasMaxLength(30)
            .IsRequired();
        
        builder.Property(x => x.Fluency)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
    }
}