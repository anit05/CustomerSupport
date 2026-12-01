namespace CustomerSupport.Mvc.Models.Api
{
    public sealed class AIConversationReply
    {
        public Guid ConversationId { get; set; }
        public string Answer { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string? Model { get; set; }
        public int? InputTokens { get; set; }
        public int? OutputTokens { get; set; }
    }
}
