using CustomerSupport.API.Models;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace CustomerSupport.API.Extensions
{
  // Extension class used to configure rate limiting for AI endpoints.
  public static class AIRateLimitingExtensions
  {
    // Register and configure the ASP.NET Core rate limiting services.
    public static IServiceCollection AddAIRateLimiting(this IServiceCollection services)
    {
      services.AddRateLimiter(options =>
      {
        // Return HTTP 429 (Too Many Requests) when
        // a user exceeds the configured request limit.
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // Create a named rate limiting policy for AI generation endpoints.
        // This policy can be applied using [EnableRateLimiting("ai-generation")].
        options.AddPolicy("ai-generation", context =>
        {
          // Retrieve the authenticated user's ID from the JWT claims.
          // Use "anonymous" if the user ID is not available.
          string key = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

          // Maintain a separate rate limit for each user.
          // Requests without a user ID share the anonymous limit.
          return RateLimitPartition.GetFixedWindowLimiter(key, _ =>
              new FixedWindowRateLimiterOptions
              {
                // Allow a maximum of 5 requests within each time window.
                PermitLimit = 5,

                // Each rate limiting window lasts for one minute.
                Window = TimeSpan.FromMinutes(1),

                // Do not queue requests that exceed the limit.
                // Reject such requests immediately.
                QueueLimit = 0,

                // Automatically restore the available request permits
                // when the current time window expires.
                AutoReplenishment = true
              });
        });

        // This callback executes whenever a request is rejected
        // because the configured rate limit has been exceeded.
        options.OnRejected = async (context, ct) =>
        {
          // Return a standardized API failure response
          // containing a user-friendly error message and Trace ID.
          await context.HttpContext.Response.WriteAsJsonAsync(
              ApiResponse<object>.FailureResponse(
                  "Too many AI requests.",
                  traceId: context.HttpContext.TraceIdentifier), ct);
        };
      });

      // Return the service collection to support method chaining.
      return services;
    }
  }
}

