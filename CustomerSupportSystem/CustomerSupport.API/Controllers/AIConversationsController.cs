using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.Conversations;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/conversations")]
  [Authorize]
  public sealed class AIConversationsController : ControllerBase
  {
    // Application service that manages AI conversation operations.
    private readonly IAIConversationService _service;

    // ASP.NET Core injects the conversation service through DI.
    public AIConversationsController(IAIConversationService service)
    {
      _service = service;
    }

    // Creates a new AI conversation for the authenticated user.
    // POST: /api/ai/conversations
    [HttpPost]
    public async Task<ActionResult<ApiResponse<AIConversationResponseDTO>>> Create(
            [FromBody] CreateAIConversationRequestDTO request,
            CancellationToken ct)
    {
      // Pass the request to the Application service.
      // The service creates and saves a new conversation in SQL Server.
      var result = await _service.CreateAsync(request, ct);

      // Return HTTP 200 OK with the new conversation details.
      return Ok(ApiResponse<AIConversationResponseDTO>
          .SuccessResponse(result, "Conversation created."));
    }

    // Retrieves ALL conversations belonging to the authenticated user.
    // GET: /api/ai/conversations
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AIConversationResponseDTO>>>> List(
            CancellationToken ct)
    {
      // Retrieve all conversation sessions owned by this user.
      // The service uses GetAllForUserAsync() from the repository.
      var results = await _service.ListAsync(ct);

      // Return HTTP 200 OK with the conversation list.
      return Ok(ApiResponse<IReadOnlyList<AIConversationResponseDTO>>
          .SuccessResponse(results));
    }

    // Retrieves the complete message history of a conversation.
    // GET: /api/ai/conversations/{conversationId}/messages
    [HttpGet("{conversationId:guid}/messages")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AIConversationMessageResponseDTO>>>> Messages(
            Guid conversationId,
            CancellationToken ct)
    {
      // conversationId identifies the conversation to retrieve.
      // The service checks that it belongs to the signed-in user.
      // It then retrieves ALL messages in SequenceNumber order.
      var results = await _service.GetMessagesAsync(
          conversationId,
          ct);

      // Return HTTP 200 OK with the stored conversation messages.
      return Ok(ApiResponse<IReadOnlyList<AIConversationMessageResponseDTO>>
          .SuccessResponse(results));
    }

    // Sends a new message to the AI assistant.
    // POST: /api/ai/conversations/{conversationId}/messages
    [HttpPost("{conversationId:guid}/messages")]
    [EnableRateLimiting("ai-generation")]
    public async Task<ActionResult<ApiResponse<AIChatReplyResponseDTO>>> Send(
            Guid conversationId,
            [FromBody] SendAIMessageRequestDTO request,
            CancellationToken ct)
    {
      // The request contains the user's new question.
      // The service verifies conversation ownership.

      // The service retrieves ALL previous messages from SQL Server
      // and sends them with the new question to the selected AI model.
      // The AI provider is selected through Microsoft.Extensions.AI.
      var result = await _service.SendAsync(
          conversationId,
          request,
          ct);

      // The service saves both the user message and the AI reply.
      // Return HTTP 200 OK with the generated response.
      return Ok(ApiResponse<AIChatReplyResponseDTO>
          .SuccessResponse(result, "AI reply generated."));
    }

    // Deletes a conversation owned by the authenticated user.
    // DELETE: /api/ai/conversations/{conversationId}
    [HttpDelete("{conversationId:guid}")]
    public async Task<IActionResult> Delete(
        Guid conversationId,
        CancellationToken ct)
    {
      // Verify ownership and delete the conversation.
      // Related messages are deleted through cascade delete.
      await _service.DeleteAsync(conversationId, ct);

      // Return HTTP 204 No Content after successful deletion.
      return NoContent();
    }
  }
}
