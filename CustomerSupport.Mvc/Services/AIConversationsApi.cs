using CustomerSupport.Mvc.Interfaces.Services;
using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Services
{
    // Small typed wrapper around the existing Chapter 5.1 API routes.
    public sealed class AIConversationsApi : IAIConversationsApi
    {
        private readonly IApiClient _api;

        public AIConversationsApi(IApiClient api)
        {
            _api = api;
        }

        public Task<ApiResult<List<AIConversationSession>>> ListAsync(
            CancellationToken ct = default)
        {
            return _api.GetAsync<List<AIConversationSession>>(
                "api/ai/conversations", ct);
        }

        public Task<ApiResult<AIConversationSession>> CreateAsync(
            string? title, CancellationToken ct = default)
        {
            return _api.SendAsync<AIConversationSession>(
                HttpMethod.Post, "api/ai/conversations", new { title }, ct: ct);
        }

        public Task<ApiResult<List<AIConversationMessage>>> GetMessagesAsync(
            Guid id, CancellationToken ct = default)
        {
            return _api.GetAsync<List<AIConversationMessage>>(
                $"api/ai/conversations/{id:D}/messages", ct);
        }

        public Task<ApiResult<AIConversationReply>> SendAsync(
            Guid id, string message, CancellationToken ct = default)
        {
            return _api.SendAsync<AIConversationReply>(
                HttpMethod.Post,
                $"api/ai/conversations/{id:D}/messages",
                new { message }, ct: ct);
        }

        public Task<ApiResult<bool>> DeleteAsync(
            Guid id, CancellationToken ct = default)
        {
            return _api.SendAsync<bool>(
                HttpMethod.Delete, $"api/ai/conversations/{id:D}", ct: ct);
        }
    }
}
