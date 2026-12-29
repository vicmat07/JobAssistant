using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles.Queries.ListProfiles;

public record ProfileSummaryDto(Guid Id, string Name, ProfileStatus Status);
