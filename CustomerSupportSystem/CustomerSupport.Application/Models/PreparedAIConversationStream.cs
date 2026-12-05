using CustomerSupport.Domain.Entities;
using Microsoft.Extensions.AI;
namespace CustomerSupport.Application.Models
{
  // Holds the information required to generate a streaming AI reply.
  public sealed class PreparedAIConversationStream
  {
    // Conversation retrieved from SQL Server.
    // The service has already verified that the conversation
    // belongs to the authenticated user and has not expired.
    public AIConversation Conversation { get; }

    // AI client selected through our existing provider.
    public IChatClient Client { get; }

    // Contains all messages that will be sent to the AI model.
    // This includes:
    // 1. System instructions.
    // 2. Eligible saved user preferences.
    // 3. All previous conversation messages.
    // 4. The user's new question.
    public IReadOnlyList<ChatMessage> Prompt { get; }

    // Stores the new question entered by the user.
    // We keep it separately because the service must save
    // this question in SQL Server after streaming succeeds.
    public string Question { get; }

    // Receives the prepared information from the Application service.
    public PreparedAIConversationStream(
        AIConversation conversation,
        IChatClient client,
        IReadOnlyList<ChatMessage> prompt,
        string question)
    {
      Conversation = conversation;
      Client = client;
      Prompt = prompt;
      Question = question;
    }
  }
}
