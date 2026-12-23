using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.News;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

public interface ICareerService
{
    /// <summary>What the manager has won, and whether the year can be closed.</summary>
    Task<CareerDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Every finished league and cup of the save, with champions and top scorers.</summary>
    Task<HistoryDto> GetHistoryAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Closes the season and opens the next one.</summary>
    Task<SeasonRolloverDto> AdvanceAsync(string userId, Guid seasonId, CancellationToken ct = default);
}

public class CareerService(
    IAppDbContext db,
    IScheduleGenerator scheduleGenerator,
    IStandingsCalculator standings) : ICareerService
{
    /// <summary>How many risers and fallers are worth showing; a list of sixty is noise.</summary>
    private const int Highlights = 8;

    private readonly Random _random = new();

    public async Task<CareerDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        var history = await db.SeasonRecords
            .AsNoTracking()
            .Where(r => r.SeasonId == seasonId)
            .OrderByDescending(r => r.Year)
            .ToListAsync(ct);

        var competitions = await db.Competitions
            .AsNoTracking()
            .Where(c => c.SeasonId == seasonId)
            .ToListAsync(ct);

        var clubName = season.UserTeamId is { } teamId
            ? await db.Teams.Where(t => t.Id == teamId).Select(t => t.Name).FirstOrDefaultAsync(ct)
            : null;

        var all = history.Select(r => ToDto(r, season.UserTeamId)).ToList();
        var leagues = all.Where(r => r.Kind == CompetitionKind.League).ToList();

        return new CareerDto(
            season.Year,
            competitions.Count > 0 && competitions.All(c => c.IsFinished),
            clubName,
            leagues.Count(r => r.UserWon),
            leagues,
            all.Where(r => r.UserWon).ToList(),
            season.ManagerReputation,
            await OffersAsync(season, ct),
            await ManagerCareer.ToDateAsync(db, season, ct),
            AchievementsOf(season));
    }

    private static List<AchievementDto> AchievementsOf(Season season)
    {
        var held = Achievements.Read(season).ToDictionary(e => e.Kind, e => e.Year);
        return Achievements.All
            .Select(kind => new AchievementDto(kind.ToString(), Achievements.Title(kind), Achievements.Description(kind),
                held.TryGetValue(kind, out var year) ? year : null))
            .ToList();
    }

    /// <summary>The offers on the table, in the order the market made them.</summary>
    private async Task<IReadOnlyList<JobOfferDto>> OffersAsync(Season season, CancellationToken ct)
    {
        if (season.JobOffers.Count == 0)
            return [];

        var ids = season.JobOffers;
        var clubs = await db.Teams
            .AsNoTracking()
            .Include(t => t.Players)
            .Where(t => ids.Contains(t.Id))
            .ToListAsync(ct);

        return ids
            .Select(id => clubs.FirstOrDefault(c => c.Id == id))
            .OfType<Team>()
            .Select(c => new JobOfferDto(c.Id, c.Name, c.LogoUrl, c.Country, c.Division, Math.Round(c.TeamOverall, 1)))
            .ToList();
    }

    public async Task<HistoryDto> GetHistoryAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        var records = await db.SeasonRecords
            .AsNoTracking()
            .Where(r => r.SeasonId == seasonId)
            .ToListAsync(ct);

        // Leagues first, then the domestic cups, then Europe from the top down.
        static int Order(CompetitionKind kind) => kind switch
        {
            CompetitionKind.League => 0,
            CompetitionKind.DomesticCup => 1,
            CompetitionKind.ChampionsLeague => 2,
            CompetitionKind.EuropaLeague => 3,
            CompetitionKind.ConferenceLeague => 4,
            _ => 5
        };

        var groups = records
            .GroupBy(r => (r.CompetitionName, r.Kind, r.Country))
            .OrderBy(g => Order(g.Key.Kind))
            .ThenBy(g => g.Key.Country, StringComparer.Ordinal)
            .ThenBy(g => g.Key.CompetitionName, StringComparer.Ordinal)
            .Select(g => new CompetitionHistoryDto(
                g.Key.CompetitionName,
                g.Key.Kind,
                g.Key.Country,
                g.OrderByDescending(r => r.Year).Select(r => ToDto(r, season.UserTeamId)).ToList()))
            .ToList();

        return new HistoryDto(groups);
    }

    public async Task<SeasonRolloverDto> AdvanceAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);

        // Only the manager's own club is worth reporting on by name: sixty
        // squads of risers and fallers is a wall of text nobody reads. Read
        // first, since a dismissed manager has no club once the year is closed.
        var clubId = season.UserTeamId;
        var mine = clubId is { } teamId
            ? await db.Teams.Where(t => t.Id == teamId).Select(t => t.Name).FirstOrDefaultAsync(ct)
            : null;

        // The year's results, read while its matches still exist; the
        // rollover clears them. Names too, for those who leave this summer.
        var results = clubId is { } reviewed ? await YearReview.ResultsAsync(db, season.Id, reviewed, ct) : null;
        var names = clubId is { } squad
            ? await db.Players.Where(p => p.TeamId == squad).ToDictionaryAsync(p => p.Id, p => p.Name, ct)
            : [];

        var summary = await new SeasonRollover(db, scheduleGenerator, standings)
            .AdvanceAsync(season, _random, ct);

        await new Newsroom(db, standings).WriteSummerAsync(
            season, clubId, mine, summary.Board, summary.Released, summary.Retired, ct, summary.Returned,
            summary.Records.FirstOrDefault(r => r.UserRank is not null), summary.Moves, summary.Improved);

        return new SeasonRolloverDto(
            summary.Year,
            season.Year,
            summary.Records.Select(r => ToDto(r, season.UserTeamId)).ToList(),
            summary.Retired
                .Where(r => mine is null || r.TeamName == mine)
                .Select(r => new RetirementDto(r.Name, r.Age, r.Overall, r.TeamName, r.ReplacedBy))
                .ToList(),
            Pick(summary.Improved, mine, best: true),
            Pick(summary.Declined, mine, best: false),
            summary.Released.Select(r => new ReleasedDto(r.Name, r.Age, r.Overall, r.ToTeamName)).ToList(),
            summary.Board is { } b
                ? new BoardVerdictDto(b.Goal, b.TargetRank, b.FinishedRank, b.Met, b.Confidence,
                    b.Dismissed, b.ClubName, b.NextGoal, b.NextTargetRank)
                : null,
            await ReviewAsync(season, clubId, mine, summary.Year, results, names, ct));
    }

    private async Task<YearReviewDto?> ReviewAsync(
        Season season, Guid? clubId, string? clubName, int year, YearReview.Results? results,
        Dictionary<Guid, string> names, CancellationToken ct)
    {
        if (clubId is not { } id || clubName is null || results is null)
            return null;

        var lines = await db.PlayerSeasonLines.AsNoTracking()
            .Where(l => l.SeasonId == season.Id && l.Year == year && l.TeamId == id)
            .ToListAsync(ct);

        // A player who left during the year is no longer in the squad read before the rollover.
        var missing = lines.Select(l => l.PlayerId).Where(p => !names.ContainsKey(p)).ToList();
        if (missing.Count > 0)
            foreach (var p in await db.Players.Where(p => missing.Contains(p.Id)).Select(p => new { p.Id, p.Name }).ToListAsync(ct))
                names[p.Id] = p.Name;

        var (player, scorer) = YearReview.Stars(lines, names, results.Played);

        return new YearReviewDto(
            clubName, results.Played, results.Won, results.Drawn, results.Lost, results.GoalsFor, results.GoalsAgainst,
            results.BestWin, results.WorstDefeat, player, scorer, YearReview.Earned(season, year));
    }

    private static IReadOnlyList<DevelopmentDto> Pick(
        IReadOnlyList<SeasonRollover.DevelopedPlayer> players, string? club, bool best)
    {
        var ordered = players.Where(p => club is null || p.TeamName == club);

        ordered = best
            ? ordered.OrderByDescending(p => p.After - p.Before).ThenByDescending(p => p.After)
            : ordered.OrderBy(p => p.After - p.Before).ThenByDescending(p => p.Before);

        return ordered
            .Take(Highlights)
            .Select(p => new DevelopmentDto(p.Name, p.Age, p.Before, p.After, p.TeamName))
            .ToList();
    }

    private static SeasonRecordDto ToDto(SeasonRecord record, Guid? userTeamId) => new(
        record.Year,
        record.CompetitionName,
        record.Country,
        record.ChampionTeamId,
        record.ChampionTeamName,
        record.UserRank,
        record.UserPoints,
        record.UserBudget,
        userTeamId is not null && record.ChampionTeamId == userTeamId,
        record.Kind,
        record.TopScorerName,
        record.TopScorerTeamName,
        record.TopScorerGoals,
        record.PlayerOfSeasonName,
        record.PlayerOfSeasonTeamName,
        record.PlayerOfSeasonRating,
        record.YoungPlayerName,
        record.YoungPlayerTeamName,
        record.YoungPlayerRating,
        TeamOfSeason.Read(record.TeamOfSeasonJson));

    private async Task<Season> OwnedSeasonAsync(
        string userId, Guid seasonId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();

        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }
}
