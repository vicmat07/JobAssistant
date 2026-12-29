using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Users;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Infrastructure.Persistence;

internal class InfrastructureDbContext(DbContextOptions options, CurrentUser currentUser)
    : ApplicationDbContext(options, currentUser)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InfrastructureDbContext).Assembly);
        
        base.OnModelCreating(modelBuilder);
    }
}