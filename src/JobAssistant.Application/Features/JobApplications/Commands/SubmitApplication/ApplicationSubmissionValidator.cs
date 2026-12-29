using FluentValidation;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Commands.SubmitApplication;

internal class ApplicationSubmissionValidator : AbstractValidator<ApplicationSubmission>
{
    // Keeps the job description, the profile and the reply inside the model's context window.
    public const int MaxDescriptionLength = 20_000;

    public ApplicationSubmissionValidator()
    {
        RuleFor(x => x.CandidateProfileId).NotEmpty();
        RuleFor(x => x.JobInformation.Description)
            .NotEmpty()
            .MaximumLength(MaxDescriptionLength)
            .OverridePropertyName("JobDescription");
    }
}
