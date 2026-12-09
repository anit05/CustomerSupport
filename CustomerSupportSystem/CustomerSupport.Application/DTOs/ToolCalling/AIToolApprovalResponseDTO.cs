namespace CustomerSupport.Application.DTOs.ToolCalling
{
    public sealed class AIToolApprovalResponseDTO
    {
        // Unique ID of the approval request.
        public Guid ApprovalId { get; set; }

        // Requested operation: CreateTicket, ChangePriority or AssignTicket.
        public string Action { get; set; } = string.Empty;

        // Current approval status: Pending, Executed, Rejected or Expired.
        public string Status { get; set; } = string.Empty;

        // Existing ticket ID; null when proposing a new ticket.
        public int? TicketId { get; set; }

        // Product details for which the ticket is being created.
        public int? ProductId { get; set; }
        public string? ProductName { get; set; }

        // Category details of the support ticket.
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }

        // Subject and description of the proposed new ticket.
        public string? Subject { get; set; }
        public string? Description { get; set; }

        // Existing priority of the support ticket.
        public string? CurrentPriority { get; set; }

        // Requested new priority of the support ticket.
        public string? ProposedPriority { get; set; }

        // Name of the currently assigned Support Executive.
        public string? CurrentAssignee { get; set; }

        // ID and name of the proposed Support Executive for assignment.
        public int? SupportExecutiveId { get; set; }
        public string? SupportExecutiveName { get; set; }

        // Current ticket status before executing the operation.
        public string? CurrentStatus { get; set; }

        // Expected ticket status after executing the proposed assignment.
        public string? ProposedStatus { get; set; }

        // Reason for requesting a ticket priority change.
        public string? Reason { get; set; }

        // Date and time when the approval request was created.
        public DateTime CreatedAtUtc { get; set; }

        // Date and time after which the approval request becomes invalid.
        public DateTime ExpiresAtUtc { get; set; }

        // Date and time when the user approved or rejected the proposal.
        // Remains null until a human decision is recorded.
        public DateTime? DecidedAtUtc { get; set; }

        // The following properties contain the actual ticket details
        // returned after successfully executing the approved operation.
        // They remain null until the operation is successfully executed.

        // ID of the created or updated support ticket.
        public int? ResultTicketId { get; set; }

        // Ticket number of the created or updated support ticket.
        public string? ResultTicketNumber { get; set; }

        // Actual ticket status after successful execution.
        public string? ResultStatus { get; set; }

        // Actual ticket priority after successful execution.
        public string? ResultPriority { get; set; }

        // ID of the Support Executive assigned to the ticket after execution.
        // Remains null if the ticket is unassigned.
        public int? ResultAssignedToUserId { get; set; }
    }
}
