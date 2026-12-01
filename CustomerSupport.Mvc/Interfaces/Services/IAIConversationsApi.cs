using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Interfaces.Services
{
    // MVC uses the Web API; it never queries SQL Server directly.
    public interface IAIConversationsApi
    {
        Task<ApiResult<List<AIConversationSession>>> ListAsync(CancellationToken ct = default);
        Task<ApiResult<AIConversationSession>> CreateAsync(string? title, CancellationToken ct = default);
        Task<ApiResult<List<AIConversationMessage>>> GetMessagesAsync(Guid id, CancellationToken ct = default);
        Task<ApiResult<AIConversationReply>> SendAsync(Guid id, string message, CancellationToken ct = default);
        Task<ApiResult<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
