namespace CustomerSupport.Application.DTOs.AIJobs
{
  public sealed class AIReportJobResponseDTO
  {
    public Guid JobId { get; set; }
    public int TicketId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public string? Provider { get; set; }
    public string? Model { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
    public string? Result { get; set; }
    public string? ErrorMessage { get; set; }
  }
}
