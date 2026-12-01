using CustomerSupport.Application.DTOs.Conversations;

namespace CustomerSupport.Application.Interfaces.Services
{
  // Defines the operations available for managing AI conversations.
  public interface IAIConversationService
  {
    // Creates a new conversation for the authenticated user.
    // Returns the newly created conversation details.
    Task<AIConversationResponseDTO> CreateAsync(
        CreateAIConversationRequestDTO request,
        CancellationToken ct);

    // Retrieves all conversations belonging to the authenticated user.
    // Conversations are ordered by their last activity.
    Task<IReadOnlyList<AIConversationResponseDTO>> ListAsync(
        CancellationToken ct);

    // Retrieves all messages belonging to a conversation.
    // Checks ownership before returning the message history.
    // Messages are returned in their original sequence order.
    Task<IReadOnlyList<AIConversationMessageResponseDTO>> GetMessagesAsync(
        Guid conversationId,
        CancellationToken ct);

    // Sends a new user message to the selected AI model.
    // Includes the complete previous conversation history.
    // Saves the user message and AI reply in SQL Server.
    // Returns the generated AI response.
    Task<AIChatReplyResponseDTO> SendAsync(
        Guid conversationId,
        SendAIMessageRequestDTO request,
        CancellationToken ct);

    // Deletes a conversation belonging to the authenticated user.
    // Related conversation messages are deleted automatically
    // through the configured cascade-delete relationship.
    Task DeleteAsync(
        Guid conversationId,
        CancellationToken ct);
  }
}
