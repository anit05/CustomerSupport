using CustomerSupport.Mvc.Models.Api;

namespace CustomerSupport.Mvc.Models.ViewModels
{
    public sealed class AIConversationsPage
    {
        public IReadOnlyList<AIConversationSession> Conversations { get; set; }
            = Array.Empty<AIConversationSession>();

        public IReadOnlyList<AIConversationMessage> Messages { get; set; }
            = Array.Empty<AIConversationMessage>();

        public Guid? SelectedConversationId { get; set; }
        public string SelectedTitle { get; set; } = "AI conversations";
        public string DraftMessage { get; set; } = string.Empty;
        public string? LoadError { get; set; }
    }
}
