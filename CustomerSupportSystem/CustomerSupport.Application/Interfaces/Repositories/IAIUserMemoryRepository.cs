using CustomerSupport.Domain.Entities;

namespace CustomerSupport.Application.Interfaces.Repositories
{
  // Defines database operations for managing user preferences.
  public interface IAIUserMemoryRepository
  {
    // Retrieves all saved preferences belonging to a user.
    // Example: preferred_language, response_style.
    // Used to display the user's preferences in the application.
    Task<IReadOnlyList<AIUserMemory>> GetForUserAsync(
        int userId,
        CancellationToken ct);

    // Retrieves preferences that are allowed to be sent to the AI.
    // Only includes memories where:
    // 1. UserId matches the specified user.
    // 2. AllowInChat is true.
    // 3. The memory has not expired.
    //
    // nowUtc: Current UTC time used to check expiration.
    // Used when preparing the AI conversation context.
    Task<IReadOnlyList<AIUserMemory>> GetAllowedForChatAsync(
        int userId,
        DateTime nowUtc,
        CancellationToken ct);

    // Retrieves a specific preference using its key.
    // Example: userId = 10, key = "preferred_language".
    // Returns null if the preference does not exist.
    // Used when updating or deleting a saved preference.
    Task<AIUserMemory?> GetByKeyAsync(
        int userId,
        string key,
        CancellationToken ct);

    // Adds a new user preference to the DbContext.
    // The record is saved when SaveChangesAsync is called.
    Task AddAsync(
        AIUserMemory memory,
        CancellationToken ct);

    // Marks an existing user preference for deletion.
    // The record is deleted when SaveChangesAsync is called.
    void Remove(AIUserMemory memory);

    // Saves pending changes to the SQL Server database.
    // Used when adding, updating, or deleting preferences.
    Task SaveChangesAsync(CancellationToken ct);
  }
}
