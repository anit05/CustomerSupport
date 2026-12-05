using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
  // Implements the conversation repository interface.
  // Uses Entity Framework Core to manage AI conversations in SQL Server.
  public sealed class AIConversationRepository : IAIConversationRepository
  {
    // Existing DbContext used to interact with the database.
    private readonly CustomerSupportDbContext _db;

    // ASP.NET Core injects the DbContext through the constructor.
    public AIConversationRepository(CustomerSupportDbContext db)
    {
      _db = db;
    }

    // Retrieves a conversation belonging to the specified user.
    // Returns null if the conversation does not exist
    // or belongs to another user.
    public async Task<AIConversation?> GetOwnedAsync(
        Guid id,
        int userId,
        bool trackChanges,
        CancellationToken ct)
    {
      // Start building a query for the AIConversations table.
      IQueryable<AIConversation> query = _db.AIConversations;

      // Disable change tracking when we only need to read data.
      // Keep tracking enabled when we plan to update or delete.
      if (!trackChanges)
      {
        query = query.AsNoTracking();
      }

      // Find the conversation using its ID and owner's UserId.
      // Both conditions must match before returning the record.
      return await query.FirstOrDefaultAsync(
          x => x.Id == id && x.UserId == userId,
          ct);
    }

    // Retrieves all conversations belonging to the specified user.
    public async Task<IReadOnlyList<AIConversation>> GetAllForUserAsync(
        int userId,
        CancellationToken ct)
    {
      // Query the existing AIConversations table.
      return await _db.AIConversations

          // Disable tracking because these records
          // are only being retrieved for display.
          .AsNoTracking()

          // Return only conversations owned by this user.
          .Where(x => x.UserId == userId)

          // Show the most recently active conversations first.
          .OrderByDescending(x => x.LastActivityAtUtc)

          // Execute the SQL query and return all matching records.
          .ToListAsync(ct);
    }

    // Adds a new conversation to the DbContext.
    public async Task AddAsync(
        AIConversation conversation,
        CancellationToken ct)
    {
      // Mark this conversation as a new record.
      // EF Core will generate the INSERT during SaveChangesAsync.
      await _db.AIConversations.AddAsync(conversation, ct);
    }

    // Removes an existing conversation.
    public void Remove(AIConversation conversation)
    {
      // Mark the conversation for deletion.
      // When changes are saved, EF Core deletes the conversation.
      // Its messages are also deleted because of cascade delete.
      _db.AIConversations.Remove(conversation);
    }

    // Saves all pending changes in the current DbContext.
    public async Task SaveChangesAsync(CancellationToken ct)
    {
      try
      {
        // Write pending INSERT, UPDATE, and DELETE operations
        // to the existing SQL Server database.
        //
        // This can save conversation changes and new messages
        // together because both repositories share the same DbContext.
        await _db.SaveChangesAsync(ct);
      }
      catch (DbUpdateConcurrencyException)
      {
        // This exception can occur when another request
        // modifies or deletes the same conversation first.
        //
        // EF Core uses the configured RowVersion column
        // to detect conflicting updates.
        //
        // Convert the database exception into our
        // application's ConflictException.
        throw new ConflictException(
            "This conversation changed in another request. Please retry.");
      }
    }
  }
}

