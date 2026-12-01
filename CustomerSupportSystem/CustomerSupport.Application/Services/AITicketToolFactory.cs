using CustomerSupport.Application.DTOs.ToolCalling;
using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;

namespace CustomerSupport.Application.Services
{
  public sealed class AITicketToolFactory
  {
    private readonly IAITicketReadTools _ticketTools;

    public AITicketToolFactory(IAITicketReadTools ticketTools)
    {
      _ticketTools = ticketTools;
    }

    // Creates the AI function definitions that will be
    // included in the current request to the AI model.
    public IList<AITool> CreateTools()
    {
      // TOOL 1: GET TICKET STATUS
      // Convert the existing GetTicketStatusAsync() method
      // into an AI function named get_ticket_status.
      //
      // The model supplies ticketId.
      // Our application executes the actual C# method.
      AIFunction getTicketStatus = AIFunctionFactory.Create(
          (Func<int, Task<TicketStatusToolResultDTO>>)
              _ticketTools.GetTicketStatusAsync,
          name: "get_ticket_status",
          description:
              "Retrieve the current status of a support ticket " +
              "using its numeric ticket ID.");

      // TOOL 2: SEARCH VISIBLE TICKETS
      // Convert SearchVisibleTicketsAsync() into another tool.
      //
      // The model supplies a search keyword.
      // Our existing ticket service performs the database search.
      AIFunction searchTickets = AIFunctionFactory.Create(
          (Func<string, Task<IReadOnlyList<TicketSearchItemDTO>>>)
              _ticketTools.SearchVisibleTicketsAsync,
          name: "search_visible_tickets",
          description:
              "Search support tickets visible to the current " +
              "authenticated user using a keyword.");

      // Return both function definitions.
      return [getTicketStatus, searchTickets];
    }

    // Configures automatic function execution.
    // This method can be used by both normal conversation
    // and streaming conversation services.
    public IChatClient EnableToolCalling(IChatClient rawClient)
    {
      // UseFunctionInvocation() adds function invocation
      // middleware to the AI Chat Client pipeline.
      //
      // When the AI model requests one of our tools, this middleware:
      // 1. Receives the requested tool and arguments.
      // 2. Identifies the matching registered AIFunction.
      // 3. Executes the corresponding C# method.
      // 4. Sends the result back to the AI model.
      // 5. Allows the model to generate its final answer.
      //
      // This is AI client middleware, not ASP.NET Core HTTP middleware.
      return rawClient.AsBuilder()
          .UseFunctionInvocation(configure: invoker =>
          {
            // Execute tool requests one after another.
            invoker.AllowConcurrentInvocation = false;

            // Do not expose detailed tool errors to the model.
            invoker.IncludeDetailedErrors = false;
          })
          .Build();
    }
  }
}


