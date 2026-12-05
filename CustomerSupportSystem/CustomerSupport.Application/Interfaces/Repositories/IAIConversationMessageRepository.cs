using CustomerSupport.Domain.Entities;
namespace CustomerSupport.Application.Interfaces.Repositories
{
  // Defines database operations for conversation messages.
  public interface IAIConversationMessageRepository
  {
    // Retrieves all messages belonging to a conversation.
    // Messages are ordered by SequenceNumber (oldest first).
    // conversationId: Identifies the conversation.
    // ct: Allows the database operation to be cancelled.
    Task<IReadOnlyList<AIConversationMessage>> GetAllAsync(
        Guid conversationId,
        CancellationToken ct);

    // Adds a new message to the DbContext.
    // The message is saved when SaveChangesAsync is called
    // through the conversation repository.
    Task AddAsync(
        AIConversationMessage message,
        CancellationToken ct);
  }
}

