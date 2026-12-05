using CustomerSupport.Domain.Enums;
namespace CustomerSupport.Domain.Entities
{
    public sealed class AIToolApproval : BaseEntity<Guid>
    {
        // User who requested the operation.
        public int UserId { get; set; }
        public AIToolAction Action { get; set; }

        // Fields used when creating a new ticket.
        public int? ProductId { get; set; }
        public int? CategoryId { get; set; }
        public string? Subject { get; set; }
        public string? Description { get; set; }

        // Existing ticket ID; null for ticket creation.
        public int? TicketId { get; set; }

        // Used for ticket creation and priority changes.
        public TicketPriorityType? PriorityId { get; set; }

        // Used for ticket assignment.
        public int? SupportExecutiveId { get; set; }

        // Reason for changing priority.
        public string? Reason { get; set; }

        // Display values captured when the proposal is prepared.
        // These are snapshots for the approval screen.
        public string? ProductName { get; set; }
        public string? CategoryName { get; set; }
        public string? CurrentPriority { get; set; }
        public string? CurrentAssignee { get; set; }
        public string? SupportExecutiveName { get; set; }
        public string? CurrentStatus { get; set; }
        public string? ProposedStatus { get; set; }

        // Existing ticket version at proposal time; null for creation.
        public byte[]? ExpectedTicketVersion { get; set; }

        // Approval lifecycle and expiry.
        public AIToolApprovalStatus Status { get; set; } = AIToolApprovalStatus.Pending;
        public DateTime ExpiresAtUtc { get; set; }
        public int? DecidedByUserId { get; set; }
        public DateTime? DecidedAtUtc { get; set; }

        // Actual result, populated only after successful execution.
        public int? ResultTicketId { get; set; }
        public string? ResultTicketNumber { get; set; }
        public string? ResultStatus { get; set; }
        public string? ResultPriority { get; set; }
        public int? ResultAssignedToUserId { get; set; }

        // Detects simultaneous updates to this approval record.
        public byte[] RowVersion { get; set; } = [];
    }
}