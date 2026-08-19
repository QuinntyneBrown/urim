using Microsoft.AspNetCore.SignalR;
using Raffle.Api.Security;

namespace Raffle.Api.Realtime;

/// <summary>
/// Single hub for live event state. Every client may receive
/// entrantCountChanged; clients that join the organizers group with the event
/// PIN also receive attendeeJoined, attendeeAbsent, prizeChanged, and
/// winnerConfirmed. Payloads never contain phone numbers (L2-022).
/// </summary>
public class EventHub(IConfiguration configuration, PinAttemptLimiter limiter) : Hub
{
    public const string OrganizersGroup = "organizers";

    public async Task<bool> JoinOrganizers(string pin)
    {
        var configured = configuration[PinEndpointFilter.ConfigKey];
        if (string.IsNullOrEmpty(configured)) return false;

        var clientIp = Context.GetHttpContext()?.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (limiter.IsThrottled(clientIp)) return false;

        if (!PinEndpointFilter.PinMatches(pin ?? string.Empty, configured))
        {
            limiter.RecordFailure(clientIp);
            return false;
        }

        limiter.RecordSuccess(clientIp);
        await Groups.AddToGroupAsync(Context.ConnectionId, OrganizersGroup);
        return true;
    }
}
