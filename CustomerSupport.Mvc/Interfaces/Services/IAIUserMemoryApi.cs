using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Interfaces.Services
{
    public interface IAIUserMemoryApi
    {
        Task<ApiResult<List<AIUserMemory>>> ListAsync(CancellationToken ct = default);
        Task<ApiResult<AIUserMemory>> SaveAsync(
            string key, string value, bool allowInChat, CancellationToken ct = default);
        Task<ApiResult<bool>> DeleteAsync(string key, CancellationToken ct = default);
    }
}
