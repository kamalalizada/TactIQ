using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Cup;
using TactIQ.Application.Europe;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Playoffs;

/// <summary>
/// Draws each second division's play-off the week its league ends and plays
/// it in the weeks after the leagues, as the cups are played: what is due is
/// simulated, the manager's own match may wait for him to play it live, and a
/// round that is complete moves on.
/// </summary>
public class PlayoffService(IAppDbContext db, IMatchEngine matchEngine, IStandingsCalculator standingsCalculator)
{
    private readonly Random _random = new();

    /// <summary>
    /// Draws the play-off of every second division that has just finished and
    /// has a top flight above it.
    /// </summary>
    public async Task DrawAsync(Season season, CancellationToken ct = default)
    {
        var leagues = await db.Competitions
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League)
            .ToListAsync(ct);
        var drawn = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.PromotionPlayoff)
            .Select(c => c.Country)
            .ToListAsync(ct);

        var seasonLength = SeasonCalendar.Length(leagues);

        foreach (var lower in leagues.Where(l => l.Division == 2 && l.IsFinished && !drawn.Contains(l.Country)))
        {
            if (!leagues.Any(l => l.Country == lower.Country && l.Division == 1))
                continue;

            var ids = lower.Entries.Select(e => e.TeamId).ToList();
            var clubs = await db.Teams.AsNoTracking().Where(t => ids.Contains(t.Id)).ToListAsync(ct);
            var matches = await db.Matches.AsNoTracking().Where(m => m.CompetitionId == lower.Id).ToListAsync(ct);
            var table = standingsCalculator.Calculate(clubs, matches).Select(r => r.TeamId).ToList();
            var reserves = clubs.Where(c => c.IsReserveTeam).Select(c => c.Id).ToHashSet();

            if (PromotionPlayoff.Create(season.Id, lower, PromotionPlayoff.Seeds(table, id => !reserves.Contains(id)),
                    seasonLength) is { } playoff)
                db.Competitions.Add(playoff);
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Plays the play-off matches due on this day.</summary>
    public async Task<IReadOnlyList<SimulateWeekResult>> PlayDayAsync(
        Season season, int week, int day, bool includeUserMatch, CancellationToken ct = default)
    {
        var playoffs = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.PromotionPlayoff && c.WinnerTeamId == null)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

        var results = new List<SimulateWeekResult>();

        foreach (var playoff in playoffs)
        {
            var due = await db.Matches
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
                .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
                .Include(m => m.Events)
                .Where(m => m.CompetitionId == playoff.Id && !m.IsPlayed
                            && (m.WeekNumber < week || (m.WeekNumber == week && m.Day == day)))
                .ToListAsync(ct);

            var simulated = new List<Match>();
            Match? pending = null;

            foreach (var match in due)
            {
                if (!includeUserMatch && match.WeekNumber == week && IsUserMatch(match, season.UserTeamId))
                {
                    pending ??= match;
                    continue;
                }

                SeasonService.ApplyResult(match, matchEngine.SimulateInstant(match.HomeTeam, match.AwayTeam, season.UserTeamId));
                simulated.Add(match);
            }

            await db.SaveChangesAsync(ct);
            // Also when nothing was due: the manager may have played the round's last match live.
            await AdvanceAsync(playoff, ct);
            await db.SaveChangesAsync(ct);

            if (due.Count > 0)
                results.Add(new SimulateWeekResult(
                    playoff.Id,
                    week,
                    simulated.Select(m => m.ToDto(season.UserTeamId)).ToList(),
                    pending?.ToDto(season.UserTeamId),
                    week + 1,
                    playoff.IsFinished));
        }

        return results;
    }

    /// <summary>
    /// Once both semi-finals are in, the final is drawn; once the final is in,
    /// the play-off has its winner. A level match goes to penalties.
    /// </summary>
    private async Task AdvanceAsync(Competition playoff, CancellationToken ct)
    {
        if (playoff.CurrentRound is not { } round || playoff.IsFinished)
            return;

        var all = await db.Matches
            .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
            .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
            .Where(m => m.CompetitionId == playoff.Id)
            .ToListAsync(ct);
        var current = all.Where(m => m.Round == round).ToList();

        if (current.Count == 0 || current.Any(m => !m.IsPlayed))
            return;

        CupRules.SettleLevelTies(current, _random);
        var winners = current.Select(m => CupRules.Resolve([m]).WinnerTeamId).ToList();

        var entries = await db.CompetitionEntries.Where(e => e.CompetitionId == playoff.Id).ToListAsync(ct);
        foreach (var entry in entries.Where(e => current.Any(m => m.HomeTeamId == e.TeamId || m.AwayTeamId == e.TeamId)
                                                 && !winners.Contains(e.TeamId)))
            entry.Eliminated = true;

        if (round == CupRound.Final)
        {
            playoff.WinnerTeamId = winners.Single();
            return;
        }

        var seeds = PromotionPlayoff.SeedsOf(all.Where(m => m.Round == CupRound.SemiFinal).ToList());
        var seasonLength = SeasonCalendar.Length(await db.Competitions
            .AsNoTracking()
            .Where(c => c.SeasonId == playoff.SeasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct));

        db.Matches.Add(PromotionPlayoff.Final(playoff, seeds, winners[0], winners[1], seasonLength));
        playoff.CurrentRound = CupRound.Final;
    }

    private static bool IsUserMatch(Match match, Guid? userTeamId) =>
        userTeamId is not null && (match.HomeTeamId == userTeamId || match.AwayTeamId == userTeamId);
}
