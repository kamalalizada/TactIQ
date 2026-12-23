using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Matches;

/// <summary>One match a player played this season, from his side's point of view.</summary>
public record PlayerSeasonMatchDto(
    Guid MatchId,
    int Week,
    string Competition,
    Guid TeamId,
    string TeamName,
    string Opponent,
    bool AtHome,
    int GoalsFor,
    int GoalsAgainst,
    bool Started,
    int Minutes,
    int Goals,
    int Assists,
    int Shots,
    double Xg,
    double? Rating,
    int YellowCards,
    int RedCards,
    bool PlayerOfTheMatch);

/// <summary>A player's season added up.</summary>
public record PlayerSeasonTotalsDto(
    int Appearances,
    int Starts,
    int Minutes,
    int Goals,
    int Assists,
    int Shots,
    double Xg,
    double? AverageRating,
    int YellowCards,
    int RedCards,
    int PlayerOfTheMatch,
    int CleanSheets);

/// <summary>
/// A player's season so far: who he is, every match he played and the totals.
/// Only what a match report would print, so it shows nothing scouting hides.
/// </summary>
public record PlayerSeasonDto(
    Guid PlayerId,
    string Name,
    Position Position,
    int Age,
    string Nationality,
    int ShirtNumber,
    Guid TeamId,
    string TeamName,
    string? TeamLogoUrl,
    PlayerSeasonTotalsDto Totals,
    IReadOnlyList<PlayerSeasonMatchDto> Matches,
    IReadOnlyList<PlayerPastSeasonDto> History);

/// <summary>One closed season of a player's at one club, kept from the rollover.</summary>
public record PlayerPastSeasonDto(
    int Year,
    string TeamName,
    int Appearances,
    int Starts,
    int Minutes,
    int Goals,
    int Assists,
    double? AverageRating,
    int YellowCards,
    int RedCards,
    int PlayerOfTheMatch,
    int CleanSheets);

public interface IPlayerSeasonService
{
    Task<PlayerSeasonDto> GetAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct);
}

public class PlayerSeasonService(IAppDbContext db) : IPlayerSeasonService
{
    public async Task<PlayerSeasonDto> GetAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seasonId, ct);
        if (season is null || season.UserId != userId)
            throw new KeyNotFoundException("Mövsüm tapılmadı.");

        var player = await db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .FirstOrDefaultAsync(p => p.Id == playerId && p.Team.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Oyunçu tapılmadı.");

        // Every club he belonged to this year: his own, and any he moved from
        // or to since the summer, so a January signing keeps his autumn.
        var clubs = await db.Transfers
            .AsNoTracking()
            .Where(t => t.SeasonId == seasonId && t.PlayerId == playerId && t.Year == season.Year)
            .Select(t => new[] { t.FromTeamId, t.ToTeamId })
            .ToListAsync(ct);
        var teamIds = clubs.SelectMany(c => c).Append(player.TeamId).Distinct().ToList();

        var matches = await db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed && m.StatisticsJson != null
                        && (teamIds.Contains(m.HomeTeamId) || teamIds.Contains(m.AwayTeamId)))
            .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day)
            .ToListAsync(ct);

        var rows = new List<PlayerSeasonMatchDto>();
        foreach (var match in matches)
        {
            if (MatchStatisticsStore.Read(match.StatisticsJson) is not { } stats)
                continue;
            var line = stats.Players.FirstOrDefault(p => p.PlayerId == playerId && p.Minutes > 0);
            if (line is null)
                continue;

            rows.Add(Row(match, stats, line, match.Competition.Name, match.HomeTeam.Name, match.AwayTeam.Name));
        }

        var history = await db.PlayerSeasonLines
            .AsNoTracking()
            .Where(l => l.SeasonId == seasonId && l.PlayerId == playerId)
            .OrderByDescending(l => l.Year).ThenByDescending(l => l.Minutes)
            .Select(l => new PlayerPastSeasonDto(
                l.Year, l.TeamName, l.Appearances, l.Starts, l.Minutes, l.Goals, l.Assists,
                l.AverageRating, l.YellowCards, l.RedCards, l.PlayerOfTheMatch, l.CleanSheets))
            .ToListAsync(ct);

        return new PlayerSeasonDto(
            player.Id, player.Name, player.Position, player.Age, player.Nationality, player.ShirtNumber,
            player.TeamId, player.Team.Name, player.Team.LogoUrl,
            Totals(rows, player.Position), rows, history);
    }

    /// <summary>One player's line in one match, from his side's point of view.</summary>
    public static PlayerSeasonMatchDto Row(
        Match match, MatchStatistics stats, PlayerStatLine line, string competition, string homeName, string awayName)
    {
        var atHome = line.TeamId == match.HomeTeamId;
        return new PlayerSeasonMatchDto(
            match.Id,
            match.WeekNumber,
            competition,
            line.TeamId,
            atHome ? homeName : awayName,
            atHome ? awayName : homeName,
            atHome,
            atHome ? match.HomeGoals : match.AwayGoals,
            atHome ? match.AwayGoals : match.HomeGoals,
            line.Started,
            line.Minutes,
            line.Goals,
            line.Assists,
            line.Shots,
            Math.Round(line.Xg, 2),
            line.Rating,
            line.YellowCards,
            line.RedCards,
            stats.PlayerOfTheMatchId == line.PlayerId);
    }

    /// <summary>A keeper or defender on the pitch this long in a match his side kept clean has a clean sheet.</summary>
    public const int CleanSheetMinutes = 60;

    /// <summary>The season added up.</summary>
    public static PlayerSeasonTotalsDto Totals(IReadOnlyList<PlayerSeasonMatchDto> rows, Position position)
    {
        var rated = rows.Where(r => r.Rating is not null).Select(r => r.Rating!.Value).ToList();
        var keepsSheets = position is Position.GK or Position.DEF;

        return new PlayerSeasonTotalsDto(
            rows.Count,
            rows.Count(r => r.Started),
            rows.Sum(r => r.Minutes),
            rows.Sum(r => r.Goals),
            rows.Sum(r => r.Assists),
            rows.Sum(r => r.Shots),
            Math.Round(rows.Sum(r => r.Xg), 2),
            rated.Count == 0 ? null : Math.Round(rated.Average(), 2),
            rows.Sum(r => r.YellowCards),
            rows.Sum(r => r.RedCards),
            rows.Count(r => r.PlayerOfTheMatch),
            keepsSheets ? rows.Count(r => r.Minutes >= CleanSheetMinutes && r.GoalsAgainst == 0) : 0);
    }
}
