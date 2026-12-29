namespace JobAssistant.Domain.JobApplications;

public record ValidationReport(
    bool Passed,
    IReadOnlyList<ClaimCheck> ClaimChecks,
    IReadOnlyList<string> Issues);
