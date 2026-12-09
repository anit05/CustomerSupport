namespace CustomerSupport.Application.Exceptions
{
  public sealed class AIJobQuotaExceededException : Exception
  {
    public AIJobQuotaExceededException(string message) : base(message)
    {
    }
  }
}
