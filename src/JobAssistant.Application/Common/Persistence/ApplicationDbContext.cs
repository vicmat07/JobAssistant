using System.Linq.Expressions;
using JobAssistant.Application.Common.Users;
using JobAssistant.Domain.Common;
using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.ProfileImports;
using JobAssistant.Domain.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace JobAssistant.Application.Common.Persistence;

/// <summary>
/// Only shows what belongs to the <see cref="CurrentUser"/>, and assigns everything new to that user.
/// </summary>
public class ApplicationDbContext(DbContextOptions options, CurrentUser currentUser) : DbContext(options)
{
    public DbSet<CandidateProfile> CandidateProfiles { get; set; }

    public DbSet<ApplicationSubmission> ApplicationSubmissions { get; set; }

    public DbSet<JobSearch> JobSearches { get; set; }

    public DbSet<ProfileImport> ProfileImports { get; set; }

    private Guid? CurrentUserId => currentUser.Id;

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AssignOwner();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AssignOwner();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Applied to every owned type here, so that no query and no new entity can forget it.
        Expression<Func<OwnedEntity, bool>> isOwn = x => x.OwnerId == CurrentUserId;
        foreach (var type in modelBuilder.Model.GetEntityTypes().Select(x => x.ClrType).Where(x => x.IsAssignableTo(typeof(OwnedEntity))))
        {
            var entity = Expression.Parameter(type);
            var filter = ReplacingExpressionVisitor.Replace(isOwn.Parameters[0], entity, isOwn.Body);
            modelBuilder.Entity(type).HasQueryFilter(Expression.Lambda(filter, entity));
        }
    }

    private void AssignOwner()
    {
        foreach (var entry in ChangeTracker.Entries<OwnedEntity>().Where(x => x.State == EntityState.Added))
            entry.Entity.AssignTo(CurrentUserId ?? throw new InvalidOperationException("Nothing can be saved without a user."));
    }
}
