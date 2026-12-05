using CustomerSupport.API.Models;
using CustomerSupport.Application.DTOs.Conversations;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupport.API.Controllers
{
  [ApiController]
  [Route("api/ai/memory")]
  [Authorize]
  public sealed class AIUserMemoryController : ControllerBase
  {
    // Application service responsible for managing user preferences.
    private readonly IAIUserMemoryService _service;

    // ASP.NET Core injects the service through Dependency Injection.
    public AIUserMemoryController(IAIUserMemoryService service)
    {
      _service = service;
    }

    // Retrieves all saved preferences of the authenticated user.
    // GET: /api/ai/memory
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AIUserMemoryResponseDTO>>>> List(
            CancellationToken ct)
    {
      // Call the Application service to retrieve saved preferences.
      // The service identifies the user from the authentication context.
      // It returns all preferences, including disabled or expired ones.
      var result = await _service.ListAsync(ct);

      // Return HTTP 200 OK with the saved preferences.
      return Ok(ApiResponse<IReadOnlyList<AIUserMemoryResponseDTO>>
          .SuccessResponse(result));
    }

    // Creates a new preference or updates an existing preference.
    // PUT: /api/ai/memory
    [HttpPut]
    public async Task<ActionResult<ApiResponse<AIUserMemoryResponseDTO>>> Save(
            [FromBody] SaveAIUserMemoryRequestDTO request,
            CancellationToken ct)
    {
      // Read the preference details from the request body.
      // Example:
      // {
      //     "memoryKey": "preferred_language",
      //     "memoryValue": "English",
      //     "allowInChat": true
      // }

      // Call the Application service to save the preference.
      // If the key already exists for this user, update its value.
      // Otherwise, create a new preference in SQL Server.
      var result = await _service.SaveAsync(request, ct);

      // Return HTTP 200 OK with the saved preference details.
      return Ok(ApiResponse<AIUserMemoryResponseDTO>
          .SuccessResponse(result, "Preference saved."));
    }

    // Deletes a saved preference belonging to the authenticated user.
    // DELETE: /api/ai/memory/{memoryKey}
    // Example: DELETE /api/ai/memory/preferred_language
    [HttpDelete("{memoryKey}")]
    public async Task<IActionResult> Delete(
        string memoryKey,
        CancellationToken ct)
    {
      // memoryKey identifies the preference to delete.
      // The service verifies that it belongs to the current user.
      // It then removes the matching record from SQL Server.
      await _service.DeleteAsync(memoryKey, ct);

      // Return HTTP 204 No Content after successful deletion.
      return NoContent();
    }
  }
}

