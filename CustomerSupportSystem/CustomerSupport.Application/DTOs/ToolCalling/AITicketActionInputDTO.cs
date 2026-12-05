namespace CustomerSupport.Application.DTOs.ToolCalling
{
    public sealed class AITicketActionInputDTO
    {
        // Existing ticket ID (not needed for creation).
        public int TicketId { get; set; }

        // Values for ticket creation.
        public string? ProductName { get; set; }
        public string? CategoryName { get; set; }
        public string? Subject { get; set; }
        public string? Description { get; set; }

        // Requested priority, e.g. High.
        public string? Priority { get; set; }

        // Executive name or email for assignment.
        public string? SupportExecutiveName { get; set; }

        // Reason for the priority change.
        public string? Reason { get; set; }
    }
}