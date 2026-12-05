using CustomerSupport.Application.DTOs.Conversations;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.CurrentUser;
using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Application.Interfaces.Services;
using CustomerSupport.Domain.Entities;

namespace CustomerSupport.Application.Services
{
  // Implements the business logic for managing user preferences.
  // Uses the repository to perform database operations.
  public sealed class AIUserMemoryService : IAIUserMemoryService
  {
    // Repository used to access saved user preferences.
    private readonly IAIUserMemoryRepository _repository;

    // Provides information about the authenticated user.
    private readonly ICurrentUserService _currentUser;

    // ASP.NET Core injects the required dependencies.
    public AIUserMemoryService(
        IAIUserMemoryRepository repository,
        ICurrentUserService currentUser)
    {
      _repository = repository;
      _currentUser = currentUser;
    }

    // Retrieves the ID of the currently authenticated user.
    // Throws an exception if the user is not signed in.
    private int UserId()
    {
      return _currentUser.UserId
          ?? throw new UnauthorizedException(
              "Sign in to manage memory.");
    }

    // Retrieves all saved preferences for the current user.
    public async Task<IReadOnlyList<AIUserMemoryResponseDTO>> ListAsync(CancellationToken ct)
    {
      // STEP 1: Identify the authenticated user.
      int userId = UserId();

      // STEP 2: Retrieve all preferences belonging to this user.
      // Includes preferences that are disabled or expired.
      IReadOnlyList<AIUserMemory> entries =
          await _repository.GetForUserAsync(userId, ct);

      // STEP 3: Convert the entities into response DTOs.
      // Return the preferences to the API controller.
      return entries.Select(Map).ToList();
    }

    // Creates a new preference or updates an existing preference.
    public async Task<AIUserMemoryResponseDTO> SaveAsync(
        SaveAIUserMemoryRequestDTO request,
        CancellationToken ct)
    {
      // STEP 1: Identify the authenticated user.
      int userId = UserId();

      // STEP 2: Prepare the preference key.
      // Trim removes extra spaces.
      // Example: "Preferred_Language" becomes "preferred_language".
      string key = request.MemoryKey.Trim().ToLower();

      // STEP 3: Remove unnecessary spaces from the value.
      string value = request.MemoryValue.Trim();

      // STEP 4: Validate the preference key and value.
      if (key.Length < 2 || string.IsNullOrWhiteSpace(value))
      {
        throw new ApplicationValidationException(
            ["A readable memory key and value are required."]);
      }

      // STEP 5: Check whether this user already saved
      // a preference with the same key.
      AIUserMemory? entry = await _repository.GetByKeyAsync(
          userId,
          key,
          ct);

      // STEP 6: Create a new memory if the key does not exist.
      if (entry == null)
      {
        entry = new AIUserMemory
        {
          // Associate the preference with its owner.
          UserId = userId,

          // Store the normalized preference key.
          MemoryKey = key,

          // Record when the preference was created.
          CreatedAt = DateTime.UtcNow
        };

        // Add the new preference to the DbContext.
        await _repository.AddAsync(entry, ct);
      }

      // STEP 7: Set the preference value.
      // For an existing entry, this updates the stored value.
      entry.MemoryValue = value;

      // STEP 8: Store whether the user allows this preference
      // to be included in future AI conversations.
      entry.AllowInChat = request.AllowInChat;

      // STEP 9: Set the preference to expire after 90 days.
      // Expired preferences will not be included in AI prompts.
      entry.ExpiresAtUtc = DateTime.UtcNow.AddDays(90);

      // STEP 10: Record when the preference was last updated.
      entry.UpdatedAt = DateTime.UtcNow;

      // STEP 11: Save the new or updated preference in SQL Server.
      await _repository.SaveChangesAsync(ct);

      // STEP 12: Return the saved preference details.
      return Map(entry);
    }

    // Deletes a saved preference belonging to the current user.
    public async Task DeleteAsync(string memoryKey, CancellationToken ct)
    {
      // STEP 1: Identify the authenticated user.
      int userId = UserId();

      // STEP 2: Normalize the preference key.
      string key = memoryKey.Trim().ToLowerInvariant();

      // STEP 3: Find the preference using UserId and MemoryKey.
      // This prevents access to another user's preference.
      AIUserMemory? entry = await _repository.GetByKeyAsync(
          userId,
          key,
          ct);

      // STEP 4: Return an error if the preference does not exist.
      if (entry == null)
      {
        throw new NotFoundException("Saved preference not found.");
      }

      // STEP 5: Mark the preference for deletion.
      _repository.Remove(entry);

      // STEP 6: Save the deletion in SQL Server.
      await _repository.SaveChangesAsync(ct);
    }

    // Converts an AIUserMemory entity into a response DTO.
    // This prevents exposing the complete database entity.
    private static AIUserMemoryResponseDTO Map(AIUserMemory entry)
    {
      return new AIUserMemoryResponseDTO
      {
        // Identifies the saved preference.
        MemoryKey = entry.MemoryKey,

        // Contains the preference value.
        MemoryValue = entry.MemoryValue,

        // Indicates whether it may be used in AI prompts.
        AllowInChat = entry.AllowInChat,

        // Shows when the preference will expire.
        ExpiresAtUtc = entry.ExpiresAtUtc
      };
    }
  }
}
