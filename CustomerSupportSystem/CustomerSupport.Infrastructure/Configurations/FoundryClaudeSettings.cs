namespace CustomerSupport.Infrastructure.Configurations
{
  // Configuration for the Claude deployment hosted in Microsoft Foundry.
  public sealed class FoundryClaudeSettings
  {
    // Name of the configuration section in appsettings.json.
    public const string SectionName = "FoundryClaude";

    // Exact Messages API URL (used by the Part 1 HTTP demo).
    public string Endpoint { get; set; } = string.Empty;

    // Foundry parent resource name without the URL suffix.
    public string ResourceName { get; set; } = string.Empty;

    // Deployment name selected in Chapter 4.5.
    public string Deployment { get; set; } = string.Empty;

    // Key loaded from User Secrets during local development.
    public string ApiKey { get; set; } = string.Empty;
  }
}

