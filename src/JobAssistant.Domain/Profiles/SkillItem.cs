namespace JobAssistant.Domain.Profiles;

public record SkillItem(string Name, SkillProficiency Proficiency);

public enum SkillProficiency
{
    Beginner,
    Intermediate,
    Advanced
}