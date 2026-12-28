using JobAssistant.API.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.API.Extensions;

public static class JobSubmissionExtensions
{
    public static ApplicationSubmission ToModel(this JobSubmissionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new ApplicationSubmission(
            request.CandidateProfileId,
            new JobInformation(
                request.JobTitle,
                request.CompanyName,
                request.JobDescription,
                request.JobUrl,
                Location: null,
                Requirements: []));
    }
}
