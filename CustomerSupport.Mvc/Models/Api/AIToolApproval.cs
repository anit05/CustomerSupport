namespace CustomerSupport.Mvc.Models.Api
{
    // Mirrors the Web API approval response, not the database entity.
    public sealed class AIToolApproval
    {
        public Guid ApprovalId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        // Structured values used to display the proposed operation.
        public int? TicketId { get; set; }
        public int? ProductId { get; set; }
        public string? ProductName { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? Subject { get; set; }
        public string? Description { get; set; }
        public string? CurrentPriority { get; set; }
        public string? ProposedPriority { get; set; }
        public string? CurrentAssignee { get; set; }
        public int? SupportExecutiveId { get; set; }
        public string? SupportExecutiveName { get; set; }
        public string? CurrentStatus { get; set; }
        public string? ProposedStatus { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? DecidedAtUtc { get; set; }

        // Actual result after the decision endpoint executes the operation.
        public int? ResultTicketId { get; set; }
        public string? ResultTicketNumber { get; set; }
        public string? ResultStatus { get; set; }
        public string? ResultPriority { get; set; }
        public int? ResultAssignedToUserId { get; set; }

        // Presentation helpers only. The Web API enforces the actual rules.
        public string DisplayStatus => Status == "Pending" && ExpiresAtUtc <= DateTime.UtcNow
            ? "Expired" : Status;

        public string ActionLabel => Action switch
        {
            "CreateTicket" => "Create support ticket",
            "ChangePriority" => "Change ticket priority",
            "AssignTicket" => "Assign support ticket",
            _ => Action
        };
    }
}
