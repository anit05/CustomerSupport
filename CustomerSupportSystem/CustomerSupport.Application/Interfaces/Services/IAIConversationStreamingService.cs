using CustomerSupport.Application.DTOs.Conversations;
using CustomerSupport.Application.Models;

namespace CustomerSupport.Application.Interfaces.Services
{
  // Defines the operations required to stream AI responses
  // within existing conversations
  public interface IAIConversationStreamingService
  {
    // Validates the conversation and prepares the AI request.
    // conversationId: Identifies the existing conversation.
    // request: Contains the new message entered by the user.
    // ct: Allows the operation to be cancelled.
    //
    // Returns the validated conversation, selected AI client,
    // complete message history, and new user question.
    Task<PreparedAIConversationStream> PrepareAsync(
        Guid conversationId,
        SendAIMessageRequestDTO request,
        CancellationToken ct);

    // Generates an AI reply incrementally.
    // prepared: Contains all information prepared by PrepareAsync().
    // IAsyncEnumerable<AIStreamEventDTO> allows the controller
    // to receive individual streaming updates asynchronously.
    IAsyncEnumerable<AIStreamEventDTO> StreamAsync(
        PreparedAIConversationStream prepared,
        CancellationToken ct);
  }
}

