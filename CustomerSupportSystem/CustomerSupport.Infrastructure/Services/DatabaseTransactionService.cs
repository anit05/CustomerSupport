using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Infrastructure.Data;
using System.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Services
{
    public sealed class DatabaseTransactionService : IDatabaseTransactionService
    {
        // DbContext used to perform database operations
        // and manage database transactions.
        private readonly CustomerSupportDbContext _context;

        // Inject the DbContext using Dependency Injection.
        public DatabaseTransactionService(CustomerSupportDbContext context)
        {
            _context = context;
        }

        // Execute the supplied business operation within a database transaction.
        // T represents the type of result returned by the operation.
        // Func<Task<T>> represents an asynchronous method that returns a result of type T.
        public async Task<T> ExecuteAsync<T>(
            Func<Task<T>> operation, CancellationToken ct)
        {
            // Start a new database transaction using Serializable isolation.
            // The await using statement automatically disposes the transaction.
            // If an exception occurs before committing, the uncommitted
            // database changes are automatically rolled back.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);

            // Execute the asynchronous business operation supplied by the caller.
            // For example, create or update a support ticket and update
            // its corresponding approval record within the same transaction.
            T result = await operation();

            // Commit the transaction only if the operation completes successfully.
            // This permanently saves all database changes made within
            // the transaction. If any operation fails, this statement
            // will not be executed.
            await transaction.CommitAsync(ct);

            // Return the result of the successfully completed business operation
            // to the calling service.
            return result;
        }
    }
}