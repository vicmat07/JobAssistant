using FluentValidation;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Validators;

internal class JobSearchValidator : AbstractValidator<JobSearch>
{
    public JobSearchValidator()
    {
        RuleFor(x => x.CandidateProfileId).NotEmpty();
        RuleFor(x => x.Query).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.MaxResults).InclusiveBetween(1, 20);
        RuleFor(x => x.IntervalHours).InclusiveBetween(1, 24 * 7);
    }
}
