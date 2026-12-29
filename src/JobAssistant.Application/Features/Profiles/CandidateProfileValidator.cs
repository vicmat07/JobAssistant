using FluentValidation;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles;

// Maximum lengths mirror the column sizes configured in Infrastructure.
internal class CandidateProfileValidator : AbstractValidator<CandidateProfile>
{
    public const int MaxNameLength = 200;
    public const int MaxEmailLength = 254;
    public const int MaxTitleLength = 100;
    public const int MaxExperienceDescriptionLength = 4000;
    public const int MaxEducationDescriptionLength = 500;
    public const int MaxLanguageLength = 30;

    public CandidateProfileValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(MaxNameLength);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(MaxEmailLength);
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Location).MaximumLength(MaxNameLength);
        RuleFor(x => x.ExperienceItems).NotEmpty();
        RuleFor(x => x.Skills).NotEmpty();

        RuleForEach(x => x.ExperienceItems).ChildRules(item =>
        {
            item.RuleFor(x => x.Employer).NotEmpty().MaximumLength(MaxTitleLength);
            item.RuleFor(x => x.Title).NotEmpty().MaximumLength(MaxTitleLength);
            item.RuleFor(x => x.Description).NotEmpty().MaximumLength(MaxExperienceDescriptionLength);
            item.RuleFor(x => x.FromDate).NotEmpty();
            item.RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate).When(x => x.ToDate is not null);
        });

        RuleForEach(x => x.EducationItems).ChildRules(item =>
        {
            item.RuleFor(x => x.Institution).NotEmpty().MaximumLength(MaxTitleLength);
            item.RuleFor(x => x.Description).NotEmpty().MaximumLength(MaxEducationDescriptionLength);
            item.RuleFor(x => x.ToDate)
                .GreaterThanOrEqualTo(x => x.FromDate)
                .When(x => x.FromDate is not null && x.ToDate is not null);
        });

        RuleForEach(x => x.Languages).ChildRules(item =>
        {
            item.RuleFor(x => x.Language).NotEmpty().MaximumLength(MaxLanguageLength);
            item.RuleFor(x => x.Fluency).IsInEnum();
        });

        RuleForEach(x => x.Skills).ChildRules(item =>
        {
            item.RuleFor(x => x.Name).NotEmpty();
            item.RuleFor(x => x.Proficiency).IsInEnum();
        });
    }
}
