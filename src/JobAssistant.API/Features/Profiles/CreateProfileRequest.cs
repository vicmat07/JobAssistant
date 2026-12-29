using JobAssistant.Domain.Profiles;

namespace JobAssistant.API.Features.Profiles;

// The rules for these values live in CandidateProfileValidator.
public record CreateProfileRequest(
    string Name,
    string? Summary,
    ICollection<CreateExperienceItemRequest> ExperienceItems,
    ICollection<CreateLanguageRequest>? Languages,
    ICollection<CreateEducationItemRequest>? EducationItems,
    ICollection<CreateSkillRequest> Skills,
    string? Email = null,
    string? Phone = null,
    string? Location = null);
    
public record CreateExperienceItemRequest(
    string Employer,
    string Title,
    DateTime FromDate,
    DateTime? ToDate,
    string Description,
    ICollection<string>? Technologies);
    
public record CreateEducationItemRequest(
    string Institution,
    string Description,
    DateTime? FromDate,
    DateTime? ToDate);
    
public record CreateLanguageRequest(
    string Language,
    LanguageProficiency Fluency);

public record CreateSkillRequest(
    string Name,
    SkillProficiency Proficiency);
