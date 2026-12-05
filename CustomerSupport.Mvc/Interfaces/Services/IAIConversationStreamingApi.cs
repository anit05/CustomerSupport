namespace CustomerSupport.Mvc.Interfaces.Services
{
    // Starts the Chapter 5.2 streaming endpoint through the existing API client.
    public interface IAIConversationStreamingApi
    {
        // Returns a live HTTP response; the MVC controller must dispose it.
        Task<HttpResponseMessage> StreamAsync(
            Guid conversationId, string message, CancellationToken ct);
    }
}
