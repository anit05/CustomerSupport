namespace CustomerSupport.Application.DTOs.AIJobs
{
  public sealed class AIReportResultDTO
  {
    public string Text { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string? Model { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
  }
}
