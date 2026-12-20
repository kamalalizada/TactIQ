using TactIQ.Application.Seasons;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Europe;

public interface IEuropeService
{
    /// <summary>Whether the season plays the in-season European format.</summary>
    Task<bool> HasNewFormatAsync(Guid seasonId, CancellationToken ct = default);

    /// <summary>Plays one European night of a season week.</summary>
    Task<IReadOnlyList<SimulateWeekResult>> PlayDayAsync(
        Season season, int week, int day, bool includeUserMatch, CancellationToken ct = default);

    /// <summary>The season's European competitions, in order of standing. Empty for an old save.</summary>
    Task<IReadOnlyList<EuropeOverviewDto>> GetOverviewAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>The manager's matches in the coming week, every competition, in day order.</summary>
    Task<IReadOnlyList<MatchDto>> GetUserWeekAsync(string userId, Guid seasonId, CancellationToken ct = default);
}
