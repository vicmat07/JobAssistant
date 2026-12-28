using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobAssistant.Infrastructure.Persistence.Configurations;

public class EducationItemConfiguration : IEntityTypeConfiguration<EducationItem>
{
    public void Configure(EntityTypeBuilder<EducationItem> builder)
    {
        builder.ToTable("EducationItems");

        builder.HasKey(x => x.Id)
            .IsClustered();

        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        
        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .IsRequired();
        
        builder.Property(x => x.Institution)
            .HasMaxLength(100)
            .IsRequired();
    }
}