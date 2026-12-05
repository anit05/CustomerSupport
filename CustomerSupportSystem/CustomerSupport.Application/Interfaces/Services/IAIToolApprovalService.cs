using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Domain.Enums;

namespace CustomerSupport.Application.Interfaces.Services
{
    public interface IAIToolApprovalService
    {
        // Validate the AI-requested operation and create a pending approval request.
        // No actual ticket operation is executed at this stage.
        Task<AIToolApprovalResponseDTO> CreateAsync(
            AIToolAction action, AITicketActionInputDTO input, CancellationToken ct);

        // Retrieve recent approval requests belonging to the currently logged-in user.
        // Used to display the approval history in the client application.
        Task<IReadOnlyList<AIToolApprovalResponseDTO>> ListAsync(CancellationToken ct);

        // Process the user's decision to approve or reject a pending request.
        // If approved, revalidate and execute the proposed business operation.
        // If rejected, update only the approval status without modifying the ticket.
        Task<AIToolApprovalResponseDTO> DecideAsync(
            AIToolApprovalDecisionRequestDTO request, CancellationToken ct);
    }
}