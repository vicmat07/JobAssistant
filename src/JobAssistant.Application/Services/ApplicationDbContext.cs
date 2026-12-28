using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

public class ApplicationDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<CandidateProfile> CandidateProfiles { get; set; }

    public DbSet<ApplicationSubmission> ApplicationSubmissions { get; set; }

    public DbSet<JobSearch> JobSearches { get; set; }

    public DbSet<ProfileImport> ProfileImports { get; set; }
}