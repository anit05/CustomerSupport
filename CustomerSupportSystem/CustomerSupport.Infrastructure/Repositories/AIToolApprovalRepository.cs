using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
    public sealed class AIToolApprovalRepository : IAIToolApprovalRepository
    {
        // DbContext used to perform database operations.
        private readonly CustomerSupportDbContext _context;

        // Inject the DbContext using Dependency Injection.
        public AIToolApprovalRepository(CustomerSupportDbContext context)
        {
            _context = context;
        }

        // Add a new approval request to the DbContext.
        public async Task AddAsync(AIToolApproval approval, CancellationToken ct)
        {
            // Mark the approval entity for insertion.
            // The record is inserted when SaveChangesAsync() is called.
            await _context.AIToolApprovals.AddAsync(approval, ct);
        }

        // Retrieve a specific approval request belonging to the specified user.
        public async Task<AIToolApproval?> GetOwnedAsync(
            Guid id, int userId, CancellationToken ct)
        {
            // Match both the approval ID and the user ID to prevent
            // users from accessing another user's approval request.
            // EF Core tracks the entity so that changes to its status
            // and execution result can be saved later.
            // Returns null if no matching approval is found.
            return await _context.AIToolApprovals.SingleOrDefaultAsync(
                x => x.Id == id && x.UserId == userId, ct);
        }

        // Retrieve the latest 50 approval requests belonging to a user.
        public async Task<IReadOnlyList<AIToolApproval>> GetAllForUserAsync(
            int userId, CancellationToken ct)
        {
            // Disable change tracking because we only need to display the data.
            return await _context.AIToolApprovals.AsNoTracking()

                // Retrieve only the specified user's approval requests.
                .Where(x => x.UserId == userId)

                // Display the most recently created approval requests first.
                .OrderByDescending(x => x.CreatedAt)

                // Limit the result to a maximum of 50 records.
                .Take(50)

                // Execute the query and return the records as a list.
                .ToListAsync(ct);
        }

        // Save all pending changes tracked by the DbContext.
        public async Task SaveChangesAsync(CancellationToken ct)
        {
            // Insert newly added approval records and update modified
            // approval records, along with any other tracked changes.
            await _context.SaveChangesAsync(ct);
        }
    }
}