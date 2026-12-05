namespace CustomerSupport.API.Azure
{
  public sealed class AzureOpenAIDemoResponseDTO
  {
    public string DeploymentName { get; set; } = string.Empty;
    public string? ModelName { get; set; }
    public string Summary { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
  }
}

