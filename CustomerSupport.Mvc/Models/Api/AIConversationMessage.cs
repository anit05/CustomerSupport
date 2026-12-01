namespace CustomerSupport.Mvc.Models.Api
{
    // Messages are returned in sequence order by the existing Web API.
    public sealed class AIConversationMessage
    {
        public int SequenceNumber { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
