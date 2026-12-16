namespace CustomerSupport.Mvc.Models.Api
{
    // Matches the AIReportJobResponseDTO returned by Chapter 5.5 Web API.
    public sealed class AIReportJob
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

        public bool IsActive => Status is "Queued" or "Running";

        public string StatusClass => Status switch
        {
            "Queued" => "job-queued",
            "Running" => "job-running",
            "Completed" => "job-completed",
            "Failed" => "job-failed",
            "Cancelled" => "job-cancelled",
            _ => "job-cancelled"
        };
    }
}
