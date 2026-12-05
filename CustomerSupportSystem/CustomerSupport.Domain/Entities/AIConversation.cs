namespace CustomerSupport.Domain.Entities
{
  // Represents one conversation session between a user and the AI assistant.
  // Each conversation can contain multiple messages.
  public sealed class AIConversation : BaseEntity<Guid>
  {
    // Identifies the user who owns this conversation.
    // This value is a foreign key referencing the Users table.
    public int UserId { get; set; }

    // A meaningful title that helps the user identify
    // the conversation in the application.
    // Example: "Payment Pending Issue".
    public string Title { get; set; } = "New conversation";

    // Stores the date and time of the most recent activity.
    // Updated whenever a new message exchange is saved.
    // Helps display the most recently used conversations first.
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;

    // Stores the sequence number to assign to the next message.
    // Sequence numbers maintain the correct message order.
    // Example:
    // User message      = 1
    // Assistant reply   = 2
    // Next user message = 3
    // Initially, the next available sequence number is 1.
    public int NextSequenceNumber { get; set; } = 1;

    // Optional expiration date and time for this conversation.
    // The application can use this value to prevent access
    // to conversations after their expiration date.
    //
    // Null means no expiration date has been specified.
    // This property does not automatically delete records.
    public DateTime? ExpiresAtUtc { get; set; }

    // Used by SQL Server and Entity Framework Core
    // to detect concurrent updates to the same conversation.
    //
    // Example:
    // If two requests try to update the conversation
    // simultaneously, RowVersion helps detect a conflict
    // instead of silently overwriting changes.
    //
    // EF Core configures this using IsRowVersion().
    public byte[] RowVersion { get; set; } = [];

    // Navigation property representing the user
    // who owns this conversation.
    // The UserId foreign key establishes the relationship.
    public User User { get; set; } = null!;

    // Navigation property containing all messages
    // associated with this conversation.
    // One conversation can contain many messages.
    // Each message belongs to one conversation.
    public ICollection<AIConversationMessage> Messages { get; set; }
        = new List<AIConversationMessage>();
  }
}

