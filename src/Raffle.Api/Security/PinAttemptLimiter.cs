using System.Collections.Concurrent;

namespace Raffle.Api.Security;

/// <summary>
/// Fixed-window throttle for failed PIN validations: 10 failures per client IP
/// per 5 minutes locks that IP out until the window elapses (L2-021).
/// </summary>
public class PinAttemptLimiter(TimeProvider time)
{
    public const int MaxFailures = 10;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, (DateTimeOffset WindowStart, int Failures)> _failures = new();

    public bool IsThrottled(string clientIp)
    {
        if (!_failures.TryGetValue(clientIp, out var entry)) return false;
        if (time.GetUtcNow() - entry.WindowStart >= Window)
        {
            _failures.TryRemove(clientIp, out _);
            return false;
        }
        return entry.Failures >= MaxFailures;
    }

    public void RecordFailure(string clientIp)
    {
        var now = time.GetUtcNow();
        _failures.AddOrUpdate(
            clientIp,
            _ => (now, 1),
            (_, entry) => now - entry.WindowStart >= Window ? (now, 1) : (entry.WindowStart, entry.Failures + 1));
    }

    public void RecordSuccess(string clientIp) => _failures.TryRemove(clientIp, out _);
}
