using JobAssistant.Domain.Common;

namespace JobAssistant.Domain.Profiles;

public class CandidateProfile : OwnedEntity
{
    public CandidateProfile(
        Guid id,
        string name,
        string summary,
        IEnumerable<ExperienceItem> experienceItems,
        IEnumerable<LanguageItem> languages,
        IEnumerable<EducationItem> educationItems,
        IEnumerable<SkillItem> skills,
        string? email = null,
        string? phone = null,
        string? location = null,
        ProfileStatus status = ProfileStatus.Approved) : this(id, name, summary)
    {
        ExperienceItems = [.. experienceItems];
        Languages = [.. languages];
        EducationItems = [.. educationItems];
        Skills = [.. skills];
        Email = email;
        Phone = phone;
        Location = location;
        Status = status;
    }

    // EF Core cannot bind navigations through a constructor, so it uses this one and fills them afterwards.
    private CandidateProfile(Guid id, string name, string summary)
    {
        Id = id;
        Name = name;
        Summary = summary;
    }

    public Guid Id { get; private set; }

    /// <summary>A profile that was typed in is approved; an imported one is a draft until a person approves it.</summary>
    public ProfileStatus Status { get; private set; }

    public string Name { get; private set; }

    public string Summary { get; private set; }

    public string? Email { get; private set; }

    public string? Phone { get; private set; }

    public string? Location { get; private set; }

    public ICollection<ExperienceItem> ExperienceItems { get; private set; } = [];

    public ICollection<LanguageItem> Languages { get; private set; } = [];

    public ICollection<EducationItem> EducationItems { get; private set; } = [];

    public ICollection<SkillItem> Skills { get; private set; } = [];

    public void Approve()
    {
        if (Status != ProfileStatus.Draft)
            throw new InvalidOperationException($"Profile {Id} is already approved.");

        Status = ProfileStatus.Approved;
    }

    /// <summary>Takes over everything from the other profile except its id and status.</summary>
    public void ReplaceDetails(CandidateProfile other)
    {
        ArgumentNullException.ThrowIfNull(other);

        Name = other.Name;
        Summary = other.Summary;
        Email = other.Email;
        Phone = other.Phone;
        Location = other.Location;
        Replace(ExperienceItems, other.ExperienceItems);
        Replace(Languages, other.Languages);
        Replace(EducationItems, other.EducationItems);
        Replace(Skills, other.Skills);
    }

    private static void Replace<T>(ICollection<T> target, ICollection<T> source)
    {
        target.Clear();
        foreach (var item in source)
            target.Add(item);
    }
}

public enum ProfileStatus
{
    Draft,
    Approved
}
