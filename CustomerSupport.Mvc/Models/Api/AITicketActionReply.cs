namespace CustomerSupport.Mvc.Models.Api
{
    // Response from POST api/ai/ticket-actions.
    public sealed class AITicketActionReply
    {
        public string Message { get; set; } = string.Empty;
        public bool RequiresApproval { get; set; }
        public AIToolApproval? Approval { get; set; }
    }
}
