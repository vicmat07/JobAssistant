namespace JobAssistant.API.Common;

public class ProcessingOptions
{
    public const string Name = "Processing";

    /// <summary>How many applications are processed at the same time.</summary>
    public int MaxConcurrency { get; set; } = 3;
}
