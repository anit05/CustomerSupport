using CustomerSupport.Application.DTOs.Conversations;

namespace CustomerSupport.Application.Interfaces.Services
{
  // Defines the operations for managing saved user preferences.
  public interface IAIUserMemoryService
  {
    // Retrieves all preferences saved by the authenticated user.
    // Returns the preferences as response DTOs.
    Task<IReadOnlyList<AIUserMemoryResponseDTO>> ListAsync(CancellationToken ct);

    // Creates a new preference or updates an existing preference.
    // Uses MemoryKey to identify the preference.
    // Returns the saved preference details.
    Task<AIUserMemoryResponseDTO> SaveAsync(
        SaveAIUserMemoryRequestDTO request,
        CancellationToken ct);

    // Deletes a preference belonging to the authenticated user.
    // memoryKey identifies which preference should be removed.
    // Example: "preferred_language".
    Task DeleteAsync(
        string memoryKey,
        CancellationToken ct);
  }
}

