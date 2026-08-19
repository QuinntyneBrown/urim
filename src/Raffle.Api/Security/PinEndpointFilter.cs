using System.Security.Cryptography;
using System.Text;

namespace Raffle.Api.Security;

/// <summary>
/// Guards organizer endpoints: validates the X-Event-Pin header against the
/// configured event PIN using a constant-time comparison (L2-020), throttling
/// repeated failures per client IP (L2-021).
/// </summary>
public class PinEndpointFilter(IConfiguration configuration, PinAttemptLimiter limiter) : IEndpointFilter
{
    public const string HeaderName = "X-Event-Pin";
    public const string ConfigKey = "EventPin";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var configured = configuration[ConfigKey];
        if (string.IsNullOrEmpty(configured))
        {
            // Fail closed: no PIN configured means no organizer access.
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Organizer access is not configured.");
        }

        var clientIp = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (limiter.IsThrottled(clientIp))
        {
            return Results.Problem(statusCode: StatusCodes.Status429TooManyRequests,
                title: "Too many failed attempts. Try again later.");
        }

        var supplied = http.Request.Headers[HeaderName].ToString();
        if (!PinMatches(supplied, configured))
        {
            limiter.RecordFailure(clientIp);
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "A valid event PIN is required.");
        }

        limiter.RecordSuccess(clientIp);
        return await next(context);
    }

    public static bool PinMatches(string supplied, string configured) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(supplied),
            Encoding.UTF8.GetBytes(configured));
}
