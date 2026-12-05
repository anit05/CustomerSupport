namespace CustomerSupport.Application.Interfaces.Services
{
    public interface IDatabaseTransactionService
    {
        // Run a business operation inside one database transaction.
        Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken ct);
    }
}