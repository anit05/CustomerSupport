namespace CustomerSupport.Mvc.Models.Api
{
    // Matches AIConversationResponseDTO returned by CustomerSupport.API.
    public sealed class AIConversationSession
    {
        public Guid ConversationId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime LastActivityAtUtc { get; set; }
    }
}
