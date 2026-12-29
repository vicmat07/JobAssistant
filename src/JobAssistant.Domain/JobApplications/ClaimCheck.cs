namespace JobAssistant.Domain.JobApplications;

public record ClaimCheck(
    string Claim,
    string Evidence,
    bool Supported);
