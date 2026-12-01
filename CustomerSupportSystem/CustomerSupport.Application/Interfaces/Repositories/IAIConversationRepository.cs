using CustomerSupport.Domain.Entities;
namespace CustomerSupport.Application.Interfaces.Repositories
{
  // Defines database operations for managing AI conversations.
  public interface IAIConversationRepository
  {
    // Retrieves a conversation only if it belongs to the given user.
    // id: Unique identifier of the conversation.
    // userId: ID of the user who owns the conversation.
    // trackChanges: true for updating, false for reading only.
    // ct: Allows the database operation to be cancelled.
    // Returns null if the conversation is not found or not owned.
    Task<AIConversation?> GetOwnedAsync(
        Guid id,
        int userId,
        bool trackChanges,
        CancellationToken ct);

    // Retrieves all conversations belonging to the specified user.
    // Conversations are ordered by last activity, newest first.
    Task<IReadOnlyList<AIConversation>> GetAllForUserAsync(
        int userId,
        CancellationToken ct);

    // Adds a new conversation to the DbContext.
    // The record is saved when SaveChangesAsync is called.
    Task AddAsync(
        AIConversation conversation,
        CancellationToken ct);

    // Marks an existing conversation for deletion.
    // The deletion is applied when SaveChangesAsync is called.
    void Remove(AIConversation conversation);

    // Saves pending changes to the existing SQL Server database.
    Task SaveChangesAsync(CancellationToken ct);
  }
}
