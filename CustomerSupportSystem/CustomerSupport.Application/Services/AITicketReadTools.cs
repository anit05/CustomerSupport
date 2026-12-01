using System.ComponentModel;
using CustomerSupport.Application.DTOs.Tickets;
using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Exceptions;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace CustomerSupport.Application.Services
{
  public sealed class AITicketReadTools : IAITicketReadTools
  {
    private readonly ITicketService _tickets;
    private readonly ILogger<AITicketReadTools> _logger;

    public AITicketReadTools(
        ITicketService tickets,
        ILogger<AITicketReadTools> logger)
    {
      _tickets = tickets;
      _logger = logger;
    }


    // TOOL 1: GET TICKET STATUS
    [Description("Get the current status of a support ticket.")]
    public async Task<TicketStatusToolResultDTO> GetTicketStatusAsync(
        [Description("The numeric ID of the ticket.")]
            int ticketId)
    {
      // STEP 1: Validate the ticket ID supplied by the AI model.
      if (ticketId <= 0)
      {
        return new TicketStatusToolResultDTO
        {
          Found = false,
          Message = "Provide a valid positive ticket ID."
        };
      }

      // Log which tool was executed for testing.
      _logger.LogInformation(
          "AI Tool Executed: get_ticket_status. TicketId={TicketId}",
          ticketId);

      try
      {
        // STEP 2: Call our existing Ticket Service.
        // The Ticket Service retrieves the information
        // from SQL Server and applies the existing
        // authorization rules for the current user.
        TicketDetailsResponseDTO ticket = await _tickets.GetByIdAsync(ticketId);

        // STEP 3: Return only the required ticket details.
        // These details are sent back to the AI model
        // by the function invocation middleware.
        return new TicketStatusToolResultDTO
        {
          Found = true,
          TicketId = ticket.Id,
          TicketNumber = ticket.TicketNumber,
          Subject = ticket.Subject,
          Status = ticket.StatusName
        };
      }
      catch (NotFoundException)
      {
        // Avoid revealing whether another user's
        // inaccessible ticket exists.
        return new TicketStatusToolResultDTO
        {
          Found = false,
          Message = "Ticket not found or not accessible."
        };
      }
    }

    // TOOL 2: SEARCH SUPPORT TICKETS
    [Description("Search support tickets visible to the signed-in user.")]
    public async Task<IReadOnlyList<TicketSearchItemDTO>> SearchVisibleTicketsAsync(
            [Description("Keyword to search for in support tickets.")]
                string keyword)
    {
      // STEP 1: Reject empty search keywords.
      // We should not allow an empty AI-generated argument
      // to initiate an unrestricted ticket search.
      if (string.IsNullOrWhiteSpace(keyword))
      {
        return [];
      }

      // Remove unwanted spaces from the keyword.
      keyword = keyword.Trim();

      // Limit the keyword length for this demonstration.
      if (keyword.Length > 100)
      {
        return [];
      }

      // Log the requested search tool.
      _logger.LogInformation("AI Tool Executed: search_visible_tickets.");

      // STEP 2: Call our existing Ticket Service.
      // SearchAsync() applies the authenticated user's
      // role-based ticket visibility rules.
      //
      // Limit the result to the first five matching tickets
      // so we do not send unnecessarily large results
      // to the AI model.
      var page = await _tickets.SearchAsync(
          new TicketQueryParameters
          {
            Search = keyword,
            PageNumber = 1,
            PageSize = 5
          });

      // STEP 3: Convert the retrieved tickets into DTOs.
      // Return only fields needed to explain the results.
      // Do not expose internal comments or complete entities.
      return page.Items.Select(ticket => new TicketSearchItemDTO
      {
        Id = ticket.Id,
        TicketNumber = ticket.TicketNumber,
        Subject = ticket.Subject,
        Status = ticket.StatusName
      }).ToList();
    }
  }
}
