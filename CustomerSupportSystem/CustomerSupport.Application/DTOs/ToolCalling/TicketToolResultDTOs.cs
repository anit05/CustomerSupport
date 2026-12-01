namespace CustomerSupport.Application.DTOs.ToolCalling
{
  // Represents the result of checking one support ticket.
  public sealed class TicketStatusToolResultDTO
  {
    // Indicates whether an accessible ticket was found.
    public bool Found { get; set; }

    // Internal numeric ticket ID.
    public int? TicketId { get; set; }

    // Human-readable ticket number.
    public string? TicketNumber { get; set; }

    // Subject of the support ticket.
    public string? Subject { get; set; }

    // Current ticket status retrieved from SQL Server.
    public string? Status { get; set; }

    // Optional message when the ticket cannot be retrieved.
    public string? Message { get; set; }
  }


  // Represents one ticket returned by a search.
  public sealed class TicketSearchItemDTO
  {
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
  }
}
