using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Cup;
using TactIQ.Application.Europe;
using TactIQ.Application.Finances;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.DomesticCups;

/// <summary>
/// Each country's cup, played midweek through the season between the clubs of
/// its league. The weakest clubs open it while the strongest wait with a bye;
/// after that every round is an open draw of single matches, a draw settled on
/// penalties, and the winner takes a Europa League place next season.
/// </summary>
public class DomesticCupService(
    IAppDbContext db,
    IMatchEngine matchEngine,
    IStandingsCalculator standingsCalculator) : IDomesticCupService
{
    private readonly Random _random = new();

    /// <summary>
    /// Draws a country's cup for the season: who plays in the opening round,
    /// and those matches. Later rounds are drawn as each one finishes.
    /// </summary>
    /// <param name="seeded">The league's clubs, best first: last season's table, or strength in a new save.</param>
    public static Competition Create(
        Guid seasonId, string country, IReadOnlyList<Guid> seeded, int seasonLength, Random random)
    {
        var competition = new Competition
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            Name = DomesticCupFormat.NameOf(country),
            Country = country,
            Kind = CompetitionKind.DomesticCup,
            TeamCount = seeded.Count
        };

        competition.Entries = seeded
            .Select(id => new CompetitionEntry { CompetitionId = competition.Id, TeamId = id })
            .ToList();

        var ties = DomesticCupFormat.FirstRoundTies(seeded.Count);
        var opening = DomesticCupFormat.Rounds(seeded.Count)[0];

        // With byes, only the weakest clubs play the opening round.
        var playing = ties > 0 ? seeded.Skip(seeded.Count - 2 * ties).ToList() : seeded.ToList();

        AddRound(competition, opening, playing, seasonLength, random);
        competition.CurrentRound = opening;
        return competition;
    }

    /// <summary>A cup for every league with at least two clubs.</summary>
    /// <param name="rankingByCountry">Each league's clubs, best first.</param>
    public static IReadOnlyList<Competition> CreateAll(
        Guid seasonId,
        IReadOnlyDictionary<string, IReadOnlyList<Guid>> rankingByCountry,
        int seasonLength,
        Random random) =>
        rankingByCountry
            .Where(r => r.Value.Count >= 2)
            .OrderBy(r => r.Key, StringComparer.Ordinal)
            .Select(r => Create(seasonId, r.Key, r.Value, seasonLength, random))
            .ToList();

    /// <summary>Pairs the clubs at random, the first drawn at home.</summary>
    private static void AddRound(
        Competition competition, CupRound round, IReadOnlyList<Guid> clubs, int seasonLength, Random random)
    {
        var drawn = clubs.OrderBy(_ => random.Next()).ToList();
        var week = DomesticCupFormat.Week(round, competition.TeamCount, seasonLength);

        for (var i = 0; i + 1 < drawn.Count; i += 2)
        {
            competition.Matches.Add(new Match
            {
                CompetitionId = competition.Id,
                Round = round,
                TieId = Guid.NewGuid(),
                WeekNumber = week,
                Day = DomesticCupFormat.Day,
                HomeTeamId = drawn[i],
                AwayTeamId = drawn[i + 1]
            });
        }
    }

    /// <summary>
    /// Plays one day's cup ties in every country. Ties left over from an
    /// earlier week — one the manager left to play live and then skipped — are
    /// settled first, so a round never stalls.
    /// </summary>
    public async Task<IReadOnlyList<SimulateWeekResult>> PlayDayAsync(
        Season season, int week, int day, bool includeUserMatch, CancellationToken ct = default)
    {
        var cups = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.DomesticCup && c.WinnerTeamId == null)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

        var results = new List<SimulateWeekResult>();

        // One light look at every cup's unplayed ties before anything heavy
        // is loaded: most days no cup plays, and a cup whose round is still
        // open has nothing to move on.
        var ids = cups.Select(c => c.Id).ToList();
        var open = await db.Matches
            .Where(m => ids.Contains(m.CompetitionId) && !m.IsPlayed)
            .Select(m => new { m.CompetitionId, m.Round, m.WeekNumber, m.Day })
            .ToListAsync(ct);

        foreach (var cup in cups)
        {
            var mine = open.Where(o => o.CompetitionId == cup.Id).ToList();
            var anyDue = mine.Any(o => o.WeekNumber < week || (o.WeekNumber == week && o.Day == day));
            if (!anyDue && mine.Any(o => o.Round == cup.CurrentRound))
                continue;

            var due = await db.Matches
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
                .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
                .Include(m => m.Events)
                .Where(m => m.CompetitionId == cup.Id && !m.IsPlayed
                            && (m.WeekNumber < week || (m.WeekNumber == week && m.Day == day)))
                .ToListAsync(ct);

            if (due.Count == 0)
            {
                // The manager may have played the round's last tie live.
                await AdvanceAsync(cup, ct);
                await db.SaveChangesAsync(ct);
                continue;
            }

            var simulated = new List<Match>();
            Match? pending = null;

            foreach (var match in due.OrderBy(m => m.WeekNumber))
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
            await AdvanceAsync(cup, ct);
            await db.SaveChangesAsync(ct);

            results.Add(new SimulateWeekResult(
                cup.Id,
                week,
                simulated.Select(m => m.ToDto(season.UserTeamId)).ToList(),
                pending?.ToDto(season.UserTeamId),
                week + 1,
                cup.IsFinished));
        }

        return results;
    }

    /// <summary>
    /// Once every tie of the current round is in: shoot-outs for the level
    /// ones, the losers out, the winners paid, and the next round drawn — or,
    /// after the final, the cup awarded.
    /// </summary>
    private async Task AdvanceAsync(Competition cup, CancellationToken ct)
    {
        if (cup.CurrentRound is not { } round || cup.IsFinished)
            return;

        var current = await db.Matches
            .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
            .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
            .Where(m => m.CompetitionId == cup.Id && m.Round == round)
            .ToListAsync(ct);

        if (current.Count == 0 || current.Any(m => !m.IsPlayed))
            return;

        CupRules.SettleLevelTies(current, _random);

        var winners = current.Select(m => CupRules.Resolve([m]).WinnerTeamId).ToList();
        var losers = current
            .SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId })
            .Except(winners)
            .ToHashSet();

        var entries = await db.CompetitionEntries
            .Where(e => e.CompetitionId == cup.Id)
            .ToListAsync(ct);

        foreach (var entry in entries.Where(e => losers.Contains(e.TeamId)))
            entry.Eliminated = true;

        var payout = new SeasonPayout(db, standingsCalculator);

        if (round == CupRound.Final)
        {
            cup.WinnerTeamId = winners.Single();
            await payout.PayCupRoundAsync(cup, round, current.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).ToList(), ct);
            return;
        }

        await payout.PayCupRoundAsync(cup, round, winners, ct);

        var next = DomesticCupFormat.After(round, cup.TeamCount)!.Value;

        // Everyone still in: this round's winners and the clubs that had a bye.
        var stillIn = entries.Where(e => !e.Eliminated).Select(e => e.TeamId).ToList();
        var seasonLength = await SeasonLengthAsync(cup.SeasonId, ct);

        AddRound(cup, next, stillIn, seasonLength, _random);
        cup.CurrentRound = next;
    }

    /// <summary>The season's length, which the cup's calendar is set against.</summary>
    public static int SeasonLength(IEnumerable<Competition> leagues) => SeasonCalendar.Length(leagues);

    private async Task<int> SeasonLengthAsync(Guid seasonId, CancellationToken ct) =>
        SeasonLength(await db.Competitions
            .AsNoTracking()
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct));

    /// <summary>Every country's cup for the cup page: who is left, and each round's ties.</summary>
    public async Task<IReadOnlyList<DomesticCupDto>> GetCupsAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seasonId, ct);
        if (season is null || season.UserId != userId)
            throw new KeyNotFoundException("Mövsüm tapılmadı.");

        var cups = await db.Competitions
            .AsNoTracking()
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.DomesticCup)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

        var ids = cups.Select(c => c.Id).ToList();
        var matches = await db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Events)
            .Where(m => ids.Contains(m.CompetitionId))
            .ToListAsync(ct);

        var seasonLength = await SeasonLengthAsync(seasonId, ct);

        var names = await db.Teams
            .AsNoTracking()
            .Where(t => t.SeasonId == seasonId)
            .Select(t => new { t.Id, t.Name })
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        return cups.Select(cup =>
        {
            var own = matches.Where(m => m.CompetitionId == cup.Id).ToList();
            var rounds = DomesticCupFormat.Rounds(cup.TeamCount)
                .Select(round => new DomesticCupRoundDto(
                    round,
                    DomesticCupFormat.Week(round, cup.TeamCount, seasonLength),
                    own.Where(m => m.Round == round)
                        .OrderBy(m => m.HomeTeam.Name)
                        .Select(m => m.ToDto(season.UserTeamId))
                        .ToList()))
                .ToList();

            return new DomesticCupDto(
                cup.Id,
                cup.Name,
                cup.Country ?? string.Empty,
                cup.CurrentRound,
                cup.WinnerTeamId,
                cup.WinnerTeamId is { } w ? names.GetValueOrDefault(w) : null,
                season.UserTeamId is { } mine && cup.Entries.Any(e => e.TeamId == mine),
                season.UserTeamId is { } me && cup.Entries.Any(e => e.TeamId == me && !e.Eliminated),
                rounds);
        }).ToList();
    }

    private static bool IsUserMatch(Match match, Guid? userTeamId) =>
        userTeamId is not null && (match.HomeTeamId == userTeamId || match.AwayTeamId == userTeamId);
}
