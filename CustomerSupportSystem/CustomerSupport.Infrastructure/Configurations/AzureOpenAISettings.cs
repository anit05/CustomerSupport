namespace CustomerSupport.Infrastructure.Configurations
{
  // Settings for the standalone Azure OpenAI resource.
  public sealed class AzureOpenAISettings
  {
    public const string SectionName = "AzureOpenAI";
    public string Endpoint { get; set; } = string.Empty;
    public string Deployment { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
  }
}
