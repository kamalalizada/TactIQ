using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Scouting;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Opponents;

public interface IOpponentReportService
{
    /// <summary>The report on the managed club's next opponent, or null when there is no match to come.</summary>
    Task<OpponentReportDto?> GetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>
    /// The scout's suggestions for the next match, played out in the engine;
    /// null when there is no match to come. Kept apart from the report, which
    /// it would slow down.
    /// </summary>
    Task<ScoutAdviceReportDto?> AdviseAsync(string userId, Guid seasonId, CancellationToken ct = default);
}

/// <summary>The scout's suggestions for one match.</summary>
public record ScoutAdviceReportDto(Guid MatchId, IReadOnlyList<ScoutAdviceDto> Advice);

public class OpponentReportService(IAppDbContext db) : IOpponentReportService
{
    public const int RecentResults = 5;
    public const int TopScorers = 3;

    public async Task<ScoutAdviceReportDto?> AdviseAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        if (await LoadAsync(userId, seasonId, ct) is not { } m)
            return null;

        return new ScoutAdviceReportDto(
            m.Next.Id, ScoutAdvice.Advise(m.Own, m.Opponent, m.UserIsHome, m.Next.Id.GetHashCode()));
    }

    private sealed record Matchup(Season Season, Match Next, Team Own, Team Opponent, bool UserIsHome);

    /// <summary>The next match and both squads as they will be at kick-off, untracked.</summary>
    private async Task<Matchup?> LoadAsync(string userId, Guid seasonId, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking()
                         .FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
                     ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");

        if (season.UserTeamId is not { } ownId)
            return null;

        var next = await db.Matches.AsNoTracking()
            .Include(m => m.Competition)
            .Where(m => m.Competition.SeasonId == seasonId && !m.IsPlayed
                        && (m.HomeTeamId == ownId || m.AwayTeamId == ownId))
            .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day)
            .FirstOrDefaultAsync(ct);
        if (next is null)
            return null;

        var userIsHome = next.HomeTeamId == ownId;
        var opponentId = userIsHome ? next.AwayTeamId : next.HomeTeamId;

        var teams = await db.Teams.AsNoTracking()
            .Include(t => t.Players)
            .Where(t => t.Id == ownId || t.Id == opponentId)
            .ToListAsync(ct);
        var own = teams.Single(t => t.Id == ownId);
        var opponent = teams.Single(t => t.Id == opponentId);

        // Condition as it will be at kick-off: the rest the week gives before
        // the match. The entities are not tracked, so nothing is written.
        var rest = OpponentReport.RestDays(season.CurrentWeek, next.WeekNumber, next.Day);
        SquadAftermath.RecoverDays(own.Players.Concat(opponent.Players), rest);

        return new Matchup(season, next, own, opponent, userIsHome);
    }

    public async Task<OpponentReportDto?> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        if (await LoadAsync(userId, seasonId, ct) is not var (season, next, own, opponent, userIsHome))
            return null;
        var ownId = own.Id;
        var opponentId = opponent.Id;

        // A match of theirs before ours this week will tire them in a way the
        // report cannot know.
        var earlier = await db.Matches.AsNoTracking()
            .Include(m => m.Competition)
            .Where(m => m.Competition.SeasonId == seasonId && !m.IsPlayed && m.Id != next.Id
                        && (m.HomeTeamId == opponentId || m.AwayTeamId == opponentId)
                        && (m.WeekNumber < next.WeekNumber || (m.WeekNumber == next.WeekNumber && m.Day < next.Day)))
            .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day)
            .FirstOrDefaultAsync(ct);

        var lens = await ScoutingLens.ForAsync(db, season, ct);
        var plan = OpponentReport.Plan(opponent, !userIsHome, own);
        var theirEleven = plan.OnPitch.OrderBy(p => p.PlayedRole)
            .Select(p => new OpponentPlayerDto(lens.Show(p.Source, opponent), p.PlayedRole))
            .ToList();
        var ourEleven = MatchEngine.PreviewSide(own, userIsHome).OnPitch.Select(p => p.Source.ToDto()).ToList();

        var played = await db.Matches.AsNoTracking()
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed
                        && (m.HomeTeamId == opponentId || m.AwayTeamId == opponentId))
            .OrderByDescending(m => m.WeekNumber).ThenByDescending(m => m.Day)
            .ToListAsync(ct);

        var recent = played.Take(RecentResults).Select(m =>
        {
            var home = m.HomeTeamId == opponentId;
            var gf = home ? m.HomeGoals : m.AwayGoals;
            var ga = home ? m.AwayGoals : m.HomeGoals;
            return new RecentResultDto(m.Id, home ? m.AwayTeam.Name : m.HomeTeam.Name, home, gf, ga, Outcome(m, opponentId));
        }).ToList();

        var meetings = played.Where(m => m.HomeTeamId == ownId || m.AwayTeamId == ownId).Select(m => Outcome(m, ownId)).ToList();

        var matchIds = played.Select(m => m.Id).ToList();
        var goals = await db.MatchEvents.AsNoTracking()
            .Where(e => matchIds.Contains(e.MatchId) && e.TeamId == opponentId
                        && e.EventType == MatchEventType.Goal && e.PlayerId != null)
            .GroupBy(e => e.PlayerId!.Value)
            .Select(g => new { PlayerId = g.Key, Goals = g.Count() })
            .OrderByDescending(g => g.Goals)
            .Take(TopScorers)
            .ToListAsync(ct);
        var names = opponent.Players.ToDictionary(p => p.Id, p => p.Name);
        var scorers = goals
            .Where(g => names.ContainsKey(g.PlayerId))
            .Select(g => new OpponentScorerDto(g.PlayerId, names[g.PlayerId], g.Goals))
            .ToList();

        return new OpponentReportDto(
            next.Id,
            next.Competition.Name,
            next.WeekNumber,
            next.Day,
            userIsHome,
            opponent.Id,
            opponent.Name,
            opponent.LogoUrl,
            opponent.Formation,
            plan.Style,
            TeamInstructionsDto.From(plan.Instructions),
            theirEleven,
            opponent.Players.Where(p => !p.IsAvailable).OrderBy(p => p.ShirtNumber).Select(p => lens.Show(p, opponent)).ToList(),
            recent,
            scorers,
            meetings.Count(o => o == "W"),
            meetings.Count(o => o == "D"),
            meetings.Count(o => o == "L"),
            Notes(plan, theirEleven, ourEleven, earlier),
            TeamInstructionsDto.From(own.Instructions));
    }

    private static List<string> Notes(MatchSide plan, List<OpponentPlayerDto> theirs, List<PlayerDto> ours, Match? earlier)
    {
        var notes = OpponentReport.Notes(plan, theirs.Select(p => p.Player).ToList(), ours);
        if (earlier is not null)
            notes.Add($"Sizdən əvvəl {earlier.Competition.Name} matçı oynayırlar: kondisiyaları burada göstəriləndən aşağı olacaq.");
        return notes;
    }

    /// <summary>"W", "D" or "L" for the given club, by the score after play; a shoot-out does not count.</summary>
    private static string Outcome(Match m, Guid teamId)
    {
        var home = m.HomeTeamId == teamId;
        var scored = home ? m.HomeGoals : m.AwayGoals;
        var conceded = home ? m.AwayGoals : m.HomeGoals;
        return scored > conceded ? "W" : scored < conceded ? "L" : "D";
    }
}
