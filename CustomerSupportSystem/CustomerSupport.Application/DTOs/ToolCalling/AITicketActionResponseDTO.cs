namespace CustomerSupport.Application.DTOs.ToolCalling
{
    public sealed class AITicketActionResponseDTO
    {
        // Message displayed to the user.
        public string Message { get; set; } = string.Empty;

        // True only when the server returned a pending approval.
        public bool RequiresApproval { get; set; }

        // Actual saved proposal; null if no proposal was created.
        public AIToolApprovalResponseDTO? Approval { get; set; }
    }
}