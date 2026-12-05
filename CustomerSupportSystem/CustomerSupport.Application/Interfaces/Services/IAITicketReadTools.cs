using System.ComponentModel;
using CustomerSupport.Application.DTOs.ToolCalling;
namespace CustomerSupport.Application.Interfaces.Services
{
  public interface IAITicketReadTools
  {
    // Retrieve the current status of a support ticket
    // that the authenticated user is allowed to access.
    [Description("Get the current status of a support ticket.")]
    Task<TicketStatusToolResultDTO> GetTicketStatusAsync(
        [Description("The numeric ID of the ticket.")] int ticketId);

    // Search support tickets using a keyword.
    // Only tickets visible to the current user are returned.
    [Description("Search support tickets visible to the signed-in user.")]
    Task<IReadOnlyList<TicketSearchItemDTO>> SearchVisibleTicketsAsync(
        [Description("Keyword to search for in support tickets.")] string keyword);
  }
}
