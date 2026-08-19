using System.Security.Cryptography;

namespace Raffle.Api.Domain;

public static class WinnerSelector
{
    /// <summary>
    /// Picks one attendee uniformly at random using a CSPRNG free of modulo
    /// bias (L2-012, L2-028).
    /// </summary>
    public static Attendee Pick(IReadOnlyList<Attendee> eligible)
    {
        ArgumentOutOfRangeException.ThrowIfZero(eligible.Count);
        return eligible[RandomNumberGenerator.GetInt32(eligible.Count)];
    }
}
