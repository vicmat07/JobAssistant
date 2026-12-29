namespace JobAssistant.Domain.Profiles;

public record LanguageItem(
    Guid Id,
    string Language,
    LanguageProficiency Fluency);

public enum LanguageProficiency
{
    Native,
    Beginner,
    Intermediate,
    Advanced
}
