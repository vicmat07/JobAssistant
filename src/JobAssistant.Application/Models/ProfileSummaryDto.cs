using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Models;

public record ProfileSummaryDto(Guid Id, string Name, ProfileStatus Status);
