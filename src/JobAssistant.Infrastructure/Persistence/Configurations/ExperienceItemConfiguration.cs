using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Persistence.Configurations;

public class ExperienceItemConfiguration : IEntityTypeConfiguration<ExperienceItem>
{
    public void Configure(EntityTypeBuilder<ExperienceItem> builder)
    {
        builder.ToTable("ExperienceItems");

        builder.HasKey(ei => ei.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        
        builder.Property(x => x.Employer)
            .HasMaxLength(100)
            .IsRequired();
        
        builder.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();
        
        builder.Property(x => x.Title)
            .HasMaxLength(100)
            .IsRequired();
    }
}