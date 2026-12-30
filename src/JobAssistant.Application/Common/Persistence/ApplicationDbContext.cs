using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.ProfileImports;
using JobAssistant.Domain.Profiles;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Common.Persistence;

/// <summary>
/// The database as the use cases see it: only what belongs to the current user. How that is done and how data is stored
/// is up to the Infrastructure project.
/// </summary>
public abstract class ApplicationDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<CandidateProfile> CandidateProfiles { get; set; }

    public DbSet<ApplicationSubmission> ApplicationSubmissions { get; set; }

    public DbSet<JobSearch> JobSearches { get; set; }

    public DbSet<ProfileImport> ProfileImports { get; set; }
}
