using System.Diagnostics;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Users;
using JobAssistant.Application.Features.JobApplications.Commands.SubmitApplication;
using JobAssistant.Application.Features.JobApplications.Matching;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Application.Features.Profiles.Queries.GetProfile;
using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobAssistant.Application.Features.JobSearches.Running;

/// <summary>Looks for new jobs, matches them against the profile and offers the ones that fit for approval.</summary>
internal class JobSearchRunner(
    ApplicationDbContext context,
    CurrentUser currentUser,
    GetProfileHandler getProfile,
    IJobSource jobSource,
    JobMatcher matcher,
    IOptions<JobSearchOptions> options,
    ILogger<JobSearchRunner> logger) : IJobSearchRunner
{
    public async Task<IReadOnlyList<Guid>> GetDueAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await context.JobSearches
            .IgnoreQueryFilters() // The searches of all users.
            .AsNoTracking()
            .Where(x => x.IsActive && x.NextRunAt <= now)
            .OrderBy(x => x.NextRunAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task RunAsync(Guid jobSearchId, CancellationToken cancellationToken)
    {
        var search = await context.JobSearches
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == jobSearchId, cancellationToken);
        if (search is not { IsActive: true })
            return;

        currentUser.ActAs(search.OwnerId);
        using var activity = Telemetry.Activities.StartActivity("Run JobSearch")
            ?.SetTag("jobassistant.work.id", jobSearchId);
        var started = Stopwatch.GetTimestamp();
        var status = "Completed";
        try
        {
            await FindMatchesAsync(search, cancellationToken);
            search.CompleteRun(DateTimeOffset.UtcNow);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is not DbUpdateException)
        {
            logger.LogError(ex, "Job search {JobSearchId} failed", jobSearchId);
            activity?.SetStatus(ActivityStatusCode.Error);
            status = "Failed";
            search.FailRun(
                ex is LlmException or JobSourceException ? ex.Message : "An unexpected error occurred while searching for jobs.",
                DateTimeOffset.UtcNow);
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{WorkType} {WorkId} is now {Status} after {Seconds:0.0} s",
            nameof(JobSearch), jobSearchId, status, Stopwatch.GetElapsedTime(started).TotalSeconds);
    }

    private async Task FindMatchesAsync(JobSearch search, CancellationToken cancellationToken)
    {
        var result = await getProfile.HandleAsync(search.CandidateProfileId, cancellationToken);
        var profile = result.Value ?? throw new InvalidOperationException(result.Error?.Message);
        var listings = await jobSource.SearchAsync(search.Query, search.Region, cancellationToken);

        var seen = await context.ApplicationSubmissions
            .Where(x => x.CandidateProfileId == search.CandidateProfileId && x.SourceJobId != null)
            .Select(x => x.SourceJobId!)
            .ToHashSetAsync(cancellationToken);
        // Not zero when this continues a run that was interrupted.
        var found = await context.ApplicationSubmissions.CountAsync(
            x => x.JobSearchId == search.Id
                 && (search.LastRunAt == null || x.CreatedAt > search.LastRunAt)
                 && x.Status != SubmissionStatus.NotMatched
                 && x.Status != SubmissionStatus.Failed,
            cancellationToken);

        var candidates = Rank(listings.Where(x => !seen.Contains(x.SourceId)), search.Query, profile)
            .Take(options.Value.MaxEvaluationsPerRun);

        foreach (var listing in candidates)
        {
            // A run takes minutes, so it notices when the search is deactivated in the meantime.
            if (found >= search.MaxResults
                || !await context.JobSearches.AnyAsync(x => x.Id == search.Id && x.IsActive, cancellationToken))
                break;

            var submission = await EvaluateAsync(search, listing, profile, cancellationToken);
            // Also saved when it does not fit, so that the next run skips it.
            context.ApplicationSubmissions.Add(submission);
            await context.SaveChangesAsync(cancellationToken);

            if (submission.Status == SubmissionStatus.AwaitingApproval)
                found++;
        }
    }

    private async Task<ApplicationSubmission> EvaluateAsync(
        JobSearch search, JobListing listing, CandidateProfileDto profile, CancellationToken cancellationToken)
    {
        const int maxLength = ApplicationSubmissionValidator.MaxDescriptionLength;
        var description = listing.Description.Length <= maxLength ? listing.Description : listing.Description[..maxLength];
        var submission = ApplicationSubmission.FromSearch(search, listing.SourceId, new JobInformation(
            listing.Title, listing.Company, description, listing.Url, listing.Location, Requirements: []));

        try
        {
            var (job, report) = await matcher.MatchAsync(submission.JobInformation, profile, cancellationToken);
            submission.RecordMatch(job, report);
        }
        // One bad listing must not end the run, but an unavailable model would fail them all.
        catch (LlmException ex) when (ex is not LlmUnavailableException)
        {
            logger.LogWarning(ex, "Listing {SourceJobId} could not be evaluated", listing.SourceId);
            submission.Fail(ex.Message);
        }

        return submission;
    }

    /// <summary>
    /// Puts the most promising listings first, because only a limited number is evaluated by the model.
    /// </summary>
    private static IEnumerable<JobListing> Rank(IEnumerable<JobListing> listings, string query, CandidateProfileDto profile)
    {
        var skills = profile.Skills.Select(x => x.Name)
            .Concat(profile.ExperienceItems.SelectMany(x => x.Technologies))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        // Words from the candidate's own job titles tell an engineering job from a sales job that mentions the same tools.
        var titleWords = profile.ExperienceItems.SelectMany(x => x.Title.Split(' '))
            .Concat(query.Split(' '))
            .Where(x => x.Length > 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return listings
            .Where(x => !string.IsNullOrWhiteSpace(x.Description))
            .DistinctBy(x => x.SourceId)
            .OrderByDescending(x => 3 * titleWords.Count(word => Mentions(x.Title, word)) + skills.Count(skill => Mentions(x.Description, skill)));
    }

    /// <summary>Whether the text contains the term as a whole word: "Java" is not mentioned by "JavaScript".</summary>
    private static bool Mentions(string text, string term)
    {
        for (var start = 0; (start = text.IndexOf(term, start, StringComparison.OrdinalIgnoreCase)) >= 0; start++)
        {
            var end = start + term.Length;
            if ((start == 0 || !char.IsLetterOrDigit(text[start - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end])))
                return true;
        }

        return false;
    }
}
