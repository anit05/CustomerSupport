namespace CustomerSupport.Application.Configurations
{
  public sealed class AIJobSettings
  {
    public const string SectionName = "AIJobs";
    public int DailyQuota { get; set; } = 20;
    public int MaxOutstandingJobs { get; set; } = 3;
  }
}
