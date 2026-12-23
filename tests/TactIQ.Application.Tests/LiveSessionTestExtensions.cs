using TactIQ.Application.Live;

namespace TactIQ.Application.Tests;

internal static class LiveSessionTestExtensions
{
    /// <summary>
    /// Plays the next minute, sending the side out after half-time without a
    /// talk, as the live loop does once the dressing room has waited.
    /// </summary>
    public static IReadOnlyList<LiveEventDto> TickOn(this LiveMatchSession session)
    {
        session.ResumeAfterHalfTimeIfDue(DateTime.MaxValue);
        return session.Tick();
    }
}
