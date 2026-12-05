using CustomerSupport.Domain.Entities;
namespace CustomerSupport.Application.Interfaces.Repositories
{
    public interface IAIToolApprovalRepository
    {
        // Add a new pending approval request to the DbContext.
        Task AddAsync(AIToolApproval approval, CancellationToken ct);

        // Retrieve an approval request using its ID and the current user's ID.
        // This prevents users from approving or rejecting another user's request.
        Task<AIToolApproval?> GetOwnedAsync(Guid id, int userId, CancellationToken ct);

        // Retrieve recent approval requests belonging to the specified user.
        // Used to display pending, executed, rejected and expired approvals.
        Task<IReadOnlyList<AIToolApproval>> GetAllForUserAsync(int userId, CancellationToken ct);

        // Save newly added approval records and changes to existing
        // approval records in the SQL Server database.
        Task SaveChangesAsync(CancellationToken ct);
    }
}