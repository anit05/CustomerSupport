using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Services
{
    public sealed class AIUserMemoryApi : IAIUserMemoryApi
    {
        private readonly IApiClient _api;

        public AIUserMemoryApi(IApiClient api)
        {
            _api = api;
        }

        public Task<ApiResult<List<AIUserMemory>>> ListAsync(
            CancellationToken ct = default)
        {
            return _api.GetAsync<List<AIUserMemory>>("api/ai/memory", ct);
        }

        public Task<ApiResult<AIUserMemory>> SaveAsync(
            string key, string value, bool allowInChat, CancellationToken ct = default)
        {
            return _api.SendAsync<AIUserMemory>(
                HttpMethod.Put,
                "api/ai/memory",
                new { memoryKey = key, memoryValue = value, allowInChat },
                ct: ct);
        }

        public Task<ApiResult<bool>> DeleteAsync(
            string key, CancellationToken ct = default)
        {
            return _api.SendAsync<bool>(
                HttpMethod.Delete,
                $"api/ai/memory/{Uri.EscapeDataString(key)}",
                ct: ct);
        }
    }
}
