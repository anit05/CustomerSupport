using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
  // Implements the user memory repository interface.
  // Uses Entity Framework Core to manage saved user preferences.
  public sealed class AIUserMemoryRepository : IAIUserMemoryRepository
  {
    // Existing DbContext used to access the SQL Server database.
    private readonly CustomerSupportDbContext _db;

    // ASP.NET Core injects the DbContext through the constructor.
    public AIUserMemoryRepository(CustomerSupportDbContext db)
    {
      _db = db;
    }

    // Retrieves all saved preferences belonging to a particular user.
    public async Task<IReadOnlyList<AIUserMemory>> GetForUserAsync(
        int userId,
        CancellationToken ct)
    {
      return await _db.AIUserMemories

          // Disable tracking because we only need to read the data.
          .AsNoTracking()

          // Retrieve preferences belonging to the specified user only.
          .Where(x => x.UserId == userId)

          // Arrange preferences alphabetically by their keys.
          .OrderBy(x => x.MemoryKey)

          // Execute the query and return all matching preferences.
          .ToListAsync(ct);
    }

    // Retrieves preferences that can be included in AI conversations.
    public async Task<IReadOnlyList<AIUserMemory>> GetAllowedForChatAsync(
        int userId,
        DateTime nowUtc,
        CancellationToken ct)
    {
      return await _db.AIUserMemories

          // Disable tracking because these records are read-only.
          .AsNoTracking()

          // Retrieve preferences that:
          // 1. Belong to the specified user.
          // 2. Have AllowInChat set to true.
          // 3. Have not expired, or have no expiration date.
          .Where(x =>
              x.UserId == userId &&
              x.AllowInChat &&
              (x.ExpiresAtUtc == null || x.ExpiresAtUtc > nowUtc))

          // Arrange the eligible preferences alphabetically.
          .OrderBy(x => x.MemoryKey)

          // Execute the query and return the eligible preferences.
          .ToListAsync(ct);
    }

    // Retrieves a specific user preference using its key.
    public Task<AIUserMemory?> GetByKeyAsync(
        int userId,
        string key,
        CancellationToken ct)
    {
      // Find the preference using both UserId and MemoryKey.
      // Returns null when no matching preference exists.
      //
      // Tracking remains enabled because the returned entity
      // may be updated or deleted by the Application service.
      return _db.AIUserMemories.FirstOrDefaultAsync(
          x => x.UserId == userId && x.MemoryKey == key,
          ct);
    }

    // Adds a new user preference to the DbContext.
    public async Task AddAsync(
        AIUserMemory memory,
        CancellationToken ct)
    {
      // Mark the preference as a new entity.
      // The INSERT occurs when SaveChangesAsync is called.
      await _db.AIUserMemories.AddAsync(memory, ct);
    }

    // Marks an existing user preference for deletion.
    public void Remove(AIUserMemory memory)
    {
      // Mark the preference for deletion.
      // The DELETE occurs when SaveChangesAsync is called.
      _db.AIUserMemories.Remove(memory);
    }

    // Saves pending changes to the existing SQL Server database.
    public async Task SaveChangesAsync(CancellationToken ct)
    {
      // Persist all pending INSERT, UPDATE, and DELETE operations.
      // This method is called after adding, updating,
      // or removing a saved preference.
      await _db.SaveChangesAsync(ct);
    }
  }
}
