
using CustomerSupport.Application.DTOs.ToolCalling;
namespace CustomerSupport.Application.Interfaces.Services
{
    // Defines the AI tool methods used to prepare ticket operations
    // that require human approval before execution.
    public interface IAITicketWriteTools
    {
        // Stores the actual approval response created during the current HTTP request.
        // Remains null if no approval request has been successfully created.
        AIToolApprovalResponseDTO? CreatedApproval { get; }

        // Stores the validation or business rule error message
        // when a proposal cannot be created.
        string? FailureMessage { get; }

        // TOOL 1: Prepare a proposal for creating a new support ticket.
        // Available only to Customers.
        // Receives the product name, subject, description, priority
        // and optional category supplied by the AI model.
        Task<object> RequestCreateTicketAsync(
            string productName,
            string subject,
            string description,
            string priority,
            string? category = null,
            CancellationToken ct = default);

        // TOOL 2: Prepare a proposal for changing an existing ticket's priority.
        // Available only to Support Executives.
        // Receives the ticket ID, requested new priority and reason for the change.
        Task<object> RequestChangeTicketPriorityAsync(
            int ticketId,
            string newPriority,
            string reason,
            CancellationToken ct = default);

        // TOOL 3: Prepare a proposal for assigning an existing support ticket.
        // Available only to Administrators.
        // Receives the ticket ID and the Support Executive's name or email.
        Task<object> RequestAssignTicketAsync(
            int ticketId,
            string supportExecutiveName,
            CancellationToken ct = default);
    }
}