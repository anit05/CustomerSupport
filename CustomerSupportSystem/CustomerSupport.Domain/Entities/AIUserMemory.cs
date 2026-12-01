namespace CustomerSupport.Domain.Entities
{
  // Represents a preference saved by a user.
  // These preferences can be reused across multiple AI conversations.
  public sealed class AIUserMemory : BaseEntity<long>
  {
    // Identifies the user who owns this memory.
    // Foreign key referencing the Users table.
    public int UserId { get; set; }

    // Identifies the type of information being remembered.
    // Examples: "preferred_language", "response_style".
    public string MemoryKey { get; set; } = string.Empty;

    // Stores the actual preference selected by the user.
    // Examples: "English", "Use simple explanations".
    public string MemoryValue { get; set; } = string.Empty;

    // Controls whether this preference can be sent to the AI model.
    // true  = Include this preference in future AI conversations.
    // false = Store the preference but do not send it to the AI.
    public bool AllowInChat { get; set; }

    // Optional expiration date and time for this memory.
    // After this date, the application should stop using it.
    // Null means no expiration date has been specified.
    // This property does not automatically delete the record.
    public DateTime? ExpiresAtUtc { get; set; }

    // Navigation property referencing the user who owns this memory.
    // One user can have multiple saved preferences.
    public User User { get; set; } = null!;
  }
}

