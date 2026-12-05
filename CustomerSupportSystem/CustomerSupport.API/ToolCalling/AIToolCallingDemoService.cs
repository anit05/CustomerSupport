using CustomerSupport.Application.Interfaces.Services;
using Microsoft.Extensions.AI;

namespace CustomerSupport.API.ToolCalling
{
  public sealed class AIToolCallingDemoService
  {
    private readonly IAIChatClientProvider _provider;

    public AIToolCallingDemoService(IAIChatClientProvider provider)
    {
      _provider = provider;
    }

    public async Task<string> AskAsync(string question, CancellationToken ct)
    {
      // Step 1: Get our existing provider-independent AI client.
      IChatClient rawClient = _provider.GetClient();

      // Step 2: Configure the AI Chat Client to support automatic tool execution.
      // By default, our rawClient communicates with the AI model,
      // but it does not automatically execute our custom C# methods.
      //
      // AsBuilder() allows us to add additional functionality to the client.
      // UseFunctionInvocation() as an AI-specific middleware component that automatically 
      // handles function execution when the AI model requests a registered tool.
      // It works in the IChatClient pipeline, not in the ASP.NET Core HTTP middleware pipeline.
      //
      // When the AI model requests a tool, this middleware:
      // 1. Receives the tool name and arguments returned by the AI model.
      // 2. Finds the matching C# function from the registered tools.
      // 3. Executes that function with the supplied arguments.
      // 4. Sends the function's result back to the AI model.
      // 5. Allows the AI model to generate the final response.

      IChatClient client = rawClient.AsBuilder()
          .UseFunctionInvocation(configure: invoker =>
          {
            // Control whether to allow concurrent invocation of functions.
            // true if multiple function calls can execute in parallel. 
            // false if function calls are processed serially. 
            // The default value is false.
            invoker.AllowConcurrentInvocation = false;

            // Controls whether detailed exception information from a failed tool execution 
            // is included in the conversation sent back to the AI model.
            // false: Do not include detailed exception information.
            // true:  Include detailed exception information.
            // The default value is "false"
            invoker.IncludeDetailedErrors = false;
          })
          .Build();

      // Step 3: Register our existing AddNumbers C# method as an AI function.
      // AddNumbers() is a normal C# method that accepts two integers
      // and returns their sum.
      // However, the AI model cannot directly understand or execute
      // a C# method.
      // AIFunctionFactory.Create() creates an AI-compatible function
      // from our existing C# method.
      //
      // It prepares the information required for tool calling:
      // 1. Function name that the AI model can request.
      // 2. Description explaining what the function does.
      // 3. Parameter expected data types.
      AIFunction addNumbers = AIFunctionFactory.Create(
          // Specify the C# method that should execute when
          // the AI model requests this function.
          // Func<int, int, int> represents a method that:
          // - Accepts two integer parameters.
          // - Returns one integer result.
          (Func<int, int, int>)ToolCallingDemoFunctions.AddNumbers,

          // Name exposed to the AI model.
          // The model uses this name when requesting the tool.
          name: "add_numbers",

          // Explain the purpose of this tool to the AI model.
          // This description helps the model decide when to use it.
          description: "Adds two integer numbers and returns their sum.");

      // Step 4: Convert MultiplyNumbers into an AI function.
      // The model will see this tool as "multiply_numbers".
      AIFunction multiplyNumbers = AIFunctionFactory.Create(
          (Func<int, int, int>)ToolCallingDemoFunctions.MultiplyNumbers,
          name: "multiply_numbers",
          description: "Multiplies two integer numbers and returns their product.");

      // Step 5: Make BOTH tools available to the AI model.
      // We do not know which operation the customer will ask for.
      // Therefore, both tools are included in ChatOptions.Tools.
      // The model can request either tool, both tools,
      // or no tool depending on the customer's question.
      var options = new ChatOptions
      {
        Tools = [addNumbers, multiplyNumbers],

        // Encourage the model to use our C# functions
        // for arithmetic operations in this demo.
        Instructions = """
                    When a user requests addition or multiplication
                    of integer numbers, use the available tools.
                    Use the tool results to provide the final answer.
                    """,

        MaxOutputTokens = 300
      };

      // Step 6: Send the question and tool definitions to the model.
      // Example: "What is 125 plus 375?"
      // The AI model can request:
      // add_numbers(125, 375)

      // UseFunctionInvocation() receives the tool request,
      // executes AddNumbers(), and sends the result back
      // to the model automatically.

      // For multiplication, the model can instead request
      // multiply_numbers().
      ChatResponse response = await client.GetResponseAsync(question, options, ct);

      // Step 7: Return the final AI-generated answer.
      return response.Text ?? string.Empty;
    }
  }
}

