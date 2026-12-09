using CustomerSupport.Application.DTOs.ToolCalling;
namespace CustomerSupport.Application.Interfaces.Services
{
    // Defines the contract for processing AI-powered ticket operations.
    public interface IAITicketActionService
    {
        // Process the user's natural language instruction using the AI model.
        Task<AITicketActionResponseDTO> ProcessAsync(
            AITicketActionRequestDTO request,
            CancellationToken ct);
    }
}