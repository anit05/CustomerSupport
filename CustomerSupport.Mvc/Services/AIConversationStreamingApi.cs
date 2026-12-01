using CustomerSupport.Mvc.Interfaces.Services;

namespace CustomerSupport.Mvc.Services
{
    // Connects the MVC streaming controller to the protected Web API endpoint.
    public sealed class AIConversationStreamingApi : IAIConversationStreamingApi
    {
        private readonly IApiClient _api;

        public AIConversationStreamingApi(IApiClient api)
        {
            _api = api;
        }

        public Task<HttpResponseMessage> StreamAsync(
            Guid conversationId, string message, CancellationToken ct)
        {
            // The API client adds the JWT (and refreshes it if necessary).
            // Request the SSE body without buffering it in memory.
            return _api.SendStreamingAsync(
                $"api/ai/conversations/{conversationId:D}/stream",
                new { message },
                ct);
        }
    }
}
