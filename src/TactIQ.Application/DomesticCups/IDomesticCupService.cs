using TactIQ.Application.Seasons;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.DomesticCups;

public interface IDomesticCupService
{
    Task<IReadOnlyList<SimulateWeekResult>> PlayDayAsync(
        Season season, int week, int day, bool includeUserMatch, CancellationToken ct = default);

    Task<IReadOnlyList<DomesticCupDto>> GetCupsAsync(string userId, Guid seasonId, CancellationToken ct = default);
}
