using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Matches;

/// <summary>One player's line on a match page.</summary>
public record PlayerMatchRowDto(
    Guid PlayerId,
    string Name,
    int ShirtNumber,
    PlayerRole Role,
    Position Position,
    bool Started,
    int Minutes,
    double? Rating,
    int Goals,
    int Assists,
    int Shots,
    int ShotsOnTarget,
    double Xg,
    int KeyPasses,
    int Tackles,
    int Blocks,
    int Saves,
    int YellowCards,
    int RedCards,
    int OwnGoals);

/// <summary>
/// Everything about one played match: the result and timeline, both sides'
/// numbers and every player's line. Statistics are null for a match from
/// before the engine kept them.
/// </summary>
public record MatchDetailDto(
    MatchDto Match,
    TeamStatLine? HomeStats,
    TeamStatLine? AwayStats,
    IReadOnlyList<PlayerMatchRowDto> HomePlayers,
    IReadOnlyList<PlayerMatchRowDto> AwayPlayers,
    Guid? PlayerOfTheMatchId);

public interface IMatchDetailService
{
    Task<MatchDetailDto> GetAsync(string userId, Guid seasonId, Guid matchId, CancellationToken ct);
}

public class MatchDetailService(IAppDbContext db) : IMatchDetailService
{
    public async Task<MatchDetailDto> GetAsync(string userId, Guid seasonId, Guid matchId, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seasonId, ct);
        if (season is null || season.UserId != userId)
            throw new KeyNotFoundException("Mövsüm tapılmadı.");

        var match = await db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Events)
            .FirstOrDefaultAsync(m => m.Id == matchId && m.Competition.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Matç tapılmadı.");

        var statistics = MatchStatisticsStore.Read(match.StatisticsJson);

        var playerIds = statistics?.Players.Select(p => p.PlayerId).ToList() ?? [];
        var players = await db.Players
            .AsNoTracking()
            .Where(p => playerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        List<PlayerMatchRowDto> Rows(Guid teamId) =>
            statistics?.Players
                .Where(l => l.TeamId == teamId && players.ContainsKey(l.PlayerId))
                .Select(l =>
                {
                    var p = players[l.PlayerId];
                    return new PlayerMatchRowDto(
                        l.PlayerId, p.Name, p.ShirtNumber, p.Role, p.Position,
                        l.Started, l.Minutes, l.Rating,
                        l.Goals, l.Assists, l.Shots, l.ShotsOnTarget, l.Xg,
                        l.KeyPasses, l.Tackles, l.Blocks, l.Saves,
                        l.YellowCards, l.RedCards, l.OwnGoals);
                })
                .OrderByDescending(r => r.Started)
                .ThenBy(r => r.Position)
                .ThenByDescending(r => r.Minutes)
                .ToList()
            ?? [];

        return new MatchDetailDto(
            match.ToDto(season.UserTeamId),
            statistics?.Home,
            statistics?.Away,
            Rows(match.HomeTeamId),
            Rows(match.AwayTeamId),
            statistics?.PlayerOfTheMatchId);
    }
}
