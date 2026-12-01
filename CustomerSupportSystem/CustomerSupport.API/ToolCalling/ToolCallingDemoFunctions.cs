using System.ComponentModel;
namespace CustomerSupport.API.ToolCalling
{
  public static class ToolCallingDemoFunctions
  {
    // TOOL 1: ADD NUMBERS
    // Explains when the AI model should use this method.
    [Description("Adds two integer numbers and returns their sum.")]
    public static int AddNumbers(
        [Description("The first number to add.")] int firstNumber,
        [Description("The second number to add.")] int secondNumber)
    {
      // Perform the addition using normal C# code.
      // The checked keyword ensures that an arithmetic overflow throws an exception
      // instead of silently producing an incorrect result.
      int result = checked(firstNumber + secondNumber);

      // Display which tool was executed in the console.
      Console.WriteLine(
          $"Tool Executed: add_numbers({firstNumber}, {secondNumber}) = {result}");

      return result;
    }

    // TOOL 2: MULTIPLY NUMBERS
    // Explains when the AI model should use this method.
    [Description("Multiplies two integer numbers and returns their product.")]
    public static int MultiplyNumbers(
        [Description("The first number to multiply.")] int firstNumber,
        [Description("The second number to multiply.")] int secondNumber)
    {
      // Perform the multiplication using normal C# code.
      int result = checked(firstNumber * secondNumber);

      // Display which tool was executed in the console.
      Console.WriteLine(
          $"Tool Executed: multiply_numbers({firstNumber}, {secondNumber}) = {result}");

      return result;
    }
  }
}

