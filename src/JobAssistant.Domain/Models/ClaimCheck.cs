namespace JobAssistant.Domain.Models;

public record ClaimCheck(
    string Claim,
    string Evidence,
    bool Supported);
