using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
  // Implements the conversation message repository interface.
  // Uses Entity Framework Core to manage messages in SQL Server.
  public sealed class AIConversationMessageRepository : IAIConversationMessageRepository
  {
    // Existing DbContext used to interact with the database.
    private readonly CustomerSupportDbContext _db;

    // ASP.NET Core injects the DbContext through the constructor.
    public AIConversationMessageRepository(CustomerSupportDbContext db)
    {
      _db = db;
    }

    // Retrieves all messages belonging to a particular conversation.
    public async Task<IReadOnlyList<AIConversationMessage>> GetAllAsync(
        Guid conversationId,
        CancellationToken ct)
    {
      // Query the AIConversationMessages table.
      return await _db.AIConversationMessages

          // Disable tracking because we only need to read messages.
          // This improves performance for read-only operations.
          .AsNoTracking()

          // Retrieve only messages belonging to the given conversation.
          .Where(x => x.ConversationId == conversationId)

          // Arrange messages in the order they were created.
          // Example:
          // Sequence 1: User asks a question.
          // Sequence 2: AI generates a reply.
          // Sequence 3: User asks a follow-up question.
          // Sequence 4: AI generates another reply.
          .OrderBy(x => x.SequenceNumber)

          // Execute the query asynchronously and return all messages.
          .ToListAsync(ct);
    }

    // Adds a new user message or AI-generated reply.
    public async Task AddAsync(
        AIConversationMessage message,
        CancellationToken ct)
    {
      // Add the message to the DbContext.
      // EF Core marks it as a new record (Added state).
      //
      // The message is not immediately inserted into SQL Server.
      // It is saved when SaveChangesAsync is called
      // through AIConversationRepository.
      await _db.AIConversationMessages.AddAsync(message, ct);
    }
  }
}
