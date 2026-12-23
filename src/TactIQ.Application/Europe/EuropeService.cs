using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Cup;
using TactIQ.Application.Finances;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Europe;

/// <summary>
/// The three European competitions, played inside the season. They are drawn
/// when a season starts, play their league phase in the first half of it and
/// their knockouts in the second, and finish in the season's last week.
/// </summary>
public class EuropeService(
    IAppDbContext db,
    IMatchEngine matchEngine,
    IStandingsCalculator standingsCalculator) : IEuropeService
{
    public static readonly IReadOnlyList<CompetitionKind> Kinds = EuropeanAllocation.Competitions;

    /// <summary>The smallest league phase the draw can be made for.</summary>
    private const int SmallestField = 12;

    private readonly Random _random = new();

    public static string NameOf(CompetitionKind kind) => kind switch
    {
        CompetitionKind.ChampionsLeague => "Champions League",
        CompetitionKind.EuropaLeague => "Europa League",
        CompetitionKind.ConferenceLeague => "Conference League",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static int MatchdaysOf(CompetitionKind kind) =>
        kind == CompetitionKind.ConferenceLeague ? 6 : 8;

    /// <summary>
    /// Builds the three competitions for a season: who is in each, and the
    /// whole league phase. A save too small to fill a competition leaves it,
    /// and every one below it, out.
    /// </summary>
    /// <param name="rankingByCountry">Each league's clubs, best first.</param>
    /// <param name="clubs">Every club's country and strength.</param>
    public static IReadOnlyList<Competition> CreateCompetitions(
        Guid seasonId,
        IReadOnlyDictionary<string, IReadOnlyList<Guid>> rankingByCountry,
        IReadOnlyDictionary<Guid, (string Country, double Strength)> clubs,
        Random random,
        IReadOnlyDictionary<string, Guid>? cupWinners = null)
    {
        var picked = EuropeanAllocation.Pick(rankingByCountry, cupWinners);
        var competitions = new List<Competition>();

        foreach (var kind in Kinds)
        {
            var entrants = picked[kind];
            var size = entrants.Count - entrants.Count % LeaguePhaseDraw.PotCount;

            if (size < SmallestField)
                break;

            var field = entrants.Take(size).ToList();

            var competition = new Competition
            {
                Id = Guid.NewGuid(),
                SeasonId = seasonId,
                Name = NameOf(kind),
                Country = null,
                Kind = kind,
                TeamCount = field.Count,
                CurrentWeek = 1,
                CurrentRound = CupRound.LeaguePhase
            };

            competition.Entries = field
                .Select(id => new CompetitionEntry { CompetitionId = competition.Id, TeamId = id })
                .ToList();

            var drawn = LeaguePhaseDraw.Draw(
                field.Select(id => new DrawEntrant(id, clubs[id].Country, clubs[id].Strength)).ToList(),
                includeOwnPot: kind != CompetitionKind.ConferenceLeague,
                random);

            var days = SeasonCalendar.DaysOf(kind);

            competition.Matches = drawn
                .GroupBy(m => m.Round)
                .SelectMany(round => round.Select((m, i) => new Match
                {
                    CompetitionId = competition.Id,
                    WeekNumber = SeasonCalendar.LeaguePhaseWeek(round.Key),
                    Day = days[i % days.Count],
                    Round = CupRound.LeaguePhase,
                    HomeTeamId = m.HomeTeamId,
                    AwayTeamId = m.AwayTeamId
                }))
                .ToList();

            competitions.Add(competition);
        }

        return competitions;
    }

    /// <summary>
    /// Ranks every league's clubs by strength, for a season with no table
    /// behind it yet. The clubs' players must be loaded.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<Guid>> RankByStrength(IEnumerable<Team> teams) =>
        teams
            .GroupBy(t => t.Country)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Guid>)g
                    .OrderByDescending(ClubStrength.Of)
                    .ThenBy(t => t.Name, StringComparer.Ordinal)
                    .Select(t => t.Id)
                    .ToList());

    public static IReadOnlyDictionary<Guid, (string Country, double Strength)> Describe(IEnumerable<Team> teams) =>
        teams.ToDictionary(t => t.Id, t => (t.Country, ClubStrength.Of(t)));

    public Task<bool> HasNewFormatAsync(Guid seasonId, CancellationToken ct = default) =>
        // The three are always created together and the old format never had
        // a Europa League, so this one check tells old saves from new ones.
        db.Competitions.AnyAsync(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.EuropaLeague, ct);

    /// <summary>
    /// Plays one European night of a season week. Matches left over from an
    /// earlier week — a manager's tie he left to play live and then skipped —
    /// are settled first, so a round can never stall.
    /// </summary>
    public async Task<IReadOnlyList<SimulateWeekResult>> PlayDayAsync(
        Season season, int week, int day, bool includeUserMatch, CancellationToken ct = default)
    {
        var competitions = await db.Competitions
            .Where(c => c.SeasonId == season.Id && Kinds.Contains(c.Kind))
            .OrderBy(c => c.Kind)
            .ToListAsync(ct);

        var results = new List<SimulateWeekResult>();

        foreach (var competition in competitions.Where(c => !c.IsFinished))
        {
            var due = await db.Matches
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
                .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
                .Include(m => m.Events)
                .Where(m => m.CompetitionId == competition.Id && !m.IsPlayed
                            && (m.WeekNumber < week || (m.WeekNumber == week && m.Day == day)))
                .ToListAsync(ct);

            // A round can finish with no match left for today: the manager may
            // have played its last one live. It is moved on all the same.
            if (due.Count == 0)
            {
                // Most such nights move nothing on, and saving would only
                // walk every tracked player looking for changes.
                if (await AdvanceAsync(competition, season, ct))
                    await db.SaveChangesAsync(ct);
                continue;
            }

            var simulated = new List<Match>();
            Match? pending = null;

            foreach (var match in due.OrderBy(m => m.WeekNumber).ThenBy(m => m.Day))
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
            await AdvanceAsync(competition, season, ct);
            await db.SaveChangesAsync(ct);

            results.Add(new SimulateWeekResult(
                competition.Id,
                week,
                simulated.Select(m => m.ToDto(season.UserTeamId)).ToList(),
                pending?.ToDto(season.UserTeamId),
                week + 1,
                competition.IsFinished));
        }

        return results;
    }

    /// <summary>
    /// Moves a competition on once every match of its current round is in:
    /// the league phase becomes a play-off, each knockout round the next, and
    /// the final a winner. Says whether it moved anything on.
    /// </summary>
    private async Task<bool> AdvanceAsync(Competition competition, Season season, CancellationToken ct)
    {
        if (competition.CurrentRound is not { } round || competition.IsFinished)
            return false;

        // Cheap checks first: most nights leave the round unfinished.
        var roundExists = await db.Matches.AnyAsync(m => m.CompetitionId == competition.Id && m.Round == round, ct);
        var roundOpen = await db.Matches.AnyAsync(m => m.CompetitionId == competition.Id && m.Round == round && !m.IsPlayed, ct);
        if (!roundExists || roundOpen)
            return false;

        var matches = await db.Matches
            .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
            .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
            .Where(m => m.CompetitionId == competition.Id)
            .ToListAsync(ct);

        var current = matches.Where(m => m.Round == round).ToList();
        if (current.Count == 0 || current.Any(m => !m.IsPlayed))
            return false;

        var entries = await db.CompetitionEntries
            .Where(e => e.CompetitionId == competition.Id)
            .ToListAsync(ct);

        var seasonLength = await SeasonLengthAsync(season.Id, ct);
        var ranked = await RankAsync(competition, entries, matches, ct);
        var rankOf = ranked.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);

        if (round == CupRound.LeaguePhase)
        {
            var lastPlace = KnockoutBracket.LastPlayoffPlace(entries.Count);
            foreach (var entry in entries.Where(e => rankOf[e.TeamId] >= lastPlace))
                entry.Eliminated = true;

            // Every club that played the league phase is paid for it.
            await PayAsync(competition, round, entries.Select(e => e.TeamId).ToList(), ct);

            var playoffs = KnockoutBracket.Playoffs(ranked);
            CreateRound(competition, CupRound.KnockoutPlayoff, "P", playoffs, seasonLength);
            competition.CurrentRound = CupRound.KnockoutPlayoff;
            return true;
        }

        CupRules.SettleLevelTies(current, _random);

        var outcomes = current
            .GroupBy(m => m.TieId!.Value)
            .Select(tie => (Position: tie.First().GroupName ?? string.Empty, Legs: tie.ToList()))
            .Select(t => (t.Position, t.Legs, Outcome: CupRules.Resolve(t.Legs)))
            .OrderBy(t => Slot(t.Position))
            .ToList();

        var winners = outcomes.Select(o => o.Outcome.WinnerTeamId).ToList();
        var losers = outcomes
            .SelectMany(o => new[] { o.Legs[0].HomeTeamId, o.Legs[0].AwayTeamId })
            .Except(winners)
            .ToHashSet();

        foreach (var entry in entries.Where(e => losers.Contains(e.TeamId)))
            entry.Eliminated = true;

        if (round == CupRound.Final)
        {
            competition.WinnerTeamId = winners.Single();

            // Both finalists are paid; only the winner gets the larger figure.
            await PayAsync(competition, round, current.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).Distinct().ToList(), ct);
            return true;
        }

        await PayAsync(competition, round, winners, ct);

        var next = KnockoutBracket.After(round, entries.Count)!.Value;

        IReadOnlyList<(Guid Seed, Guid Other)> pairs;

        if (round == CupRound.KnockoutPlayoff)
        {
            var bySeed = KnockoutBracket.FirstRound(ranked, winners);
            pairs = KnockoutBracket.BracketOrder(bySeed.Count).Select(seed => bySeed[seed - 1]).ToList();
        }
        else
        {
            // The better-placed club in the league phase plays the second leg at home.
            pairs = KnockoutBracket.NextRound(winners)
                .Select(p => rankOf[p.First] <= rankOf[p.Second] ? (p.First, p.Second) : (p.Second, p.First))
                .ToList();
        }

        CreateRound(competition, next, "K", pairs, seasonLength);
        competition.CurrentRound = next;

        return true;
    }

    /// <summary>
    /// Adds a round's ties. The seed plays the second leg at home; a final is a
    /// single match with the seed named first. Each tie's place in the bracket
    /// is kept in <see cref="Match.GroupName"/> as P1.. or K1.., which is what
    /// pairs the winners for the next round.
    /// </summary>
    private static void CreateRound(
        Competition competition,
        CupRound round,
        string prefix,
        IReadOnlyList<(Guid Seed, Guid Other)> pairs,
        int seasonLength)
    {
        var (firstWeek, secondWeek) = SeasonCalendar.KnockoutWeeks(round, seasonLength);
        var days = SeasonCalendar.DaysOf(competition.Kind);

        for (var i = 0; i < pairs.Count; i++)
        {
            var (seed, other) = pairs[i];
            var tieId = Guid.NewGuid();
            var position = $"{prefix}{i + 1}";
            var day = days[i % days.Count];

            if (secondWeek is { } second)
            {
                competition.Matches.Add(NewTieMatch(competition.Id, round, tieId, position, 1, firstWeek, day, other, seed));
                competition.Matches.Add(NewTieMatch(competition.Id, round, tieId, position, 2, second, day, seed, other));
            }
            else
            {
                competition.Matches.Add(NewTieMatch(competition.Id, round, tieId, position, null, firstWeek, day, seed, other));
            }
        }
    }

    private static Match NewTieMatch(
        Guid competitionId, CupRound round, Guid tieId, string position, int? leg, int week, int day, Guid home, Guid away) => new()
    {
        CompetitionId = competitionId,
        Round = round,
        TieId = tieId,
        GroupName = position,
        Leg = leg,
        WeekNumber = week,
        Day = day,
        HomeTeamId = home,
        AwayTeamId = away
    };

    private static int Slot(string position) =>
        int.TryParse(position.AsSpan(1), out var slot) ? slot : int.MaxValue;

    /// <summary>The league-phase table's order, which seeds every knockout round.</summary>
    private async Task<List<Guid>> RankAsync(
        Competition competition, List<CompetitionEntry> entries, List<Match> matches, CancellationToken ct)
    {
        var ids = entries.Select(e => e.TeamId).ToList();

        var strength = (await db.Teams
                .Include(t => t.Players)
                .Where(t => ids.Contains(t.Id))
                .ToListAsync(ct))
            .ToDictionary(t => t.Id, ClubStrength.Of);

        return LeaguePhaseTable
            .Build(ids, matches.Where(m => m.Round == CupRound.LeaguePhase), strength)
            .Select(r => r.TeamId)
            .ToList();
    }

    private Task PayAsync(Competition competition, CupRound round, IReadOnlyCollection<Guid> clubs, CancellationToken ct) =>
        new SeasonPayout(db, standingsCalculator).PayCupRoundAsync(competition, round, clubs, ct);

    /// <summary>The season's length: the European final is played in its last week.</summary>
    public async Task<int> SeasonLengthAsync(Guid seasonId, CancellationToken ct) =>
        SeasonCalendar.Length(await db.Competitions
            .AsNoTracking()
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct));

    public async Task<IReadOnlyList<EuropeOverviewDto>> GetOverviewAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, ct);

        var competitions = await db.Competitions
            .AsNoTracking()
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == season.Id && Kinds.Contains(c.Kind))
            .OrderBy(c => c.Kind)
            .ToListAsync(ct);

        var overview = new List<EuropeOverviewDto>();

        foreach (var competition in competitions)
        {
            var matches = await db.Matches
                .AsNoTracking()
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Events)
                .Where(m => m.CompetitionId == competition.Id)
                .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day).ThenBy(m => m.GroupName)
                .ToListAsync(ct);

            var ids = competition.Entries.Select(e => e.TeamId).ToList();
            var teams = await db.Teams
                .AsNoTracking()
                .Include(t => t.Players)
                .Where(t => ids.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, ct);

            var eliminated = competition.Entries.Where(e => e.Eliminated).Select(e => e.TeamId).ToHashSet();

            var table = LeaguePhaseTable
                .Build(ids, matches.Where(m => m.Round == CupRound.LeaguePhase), teams.ToDictionary(t => t.Key, t => ClubStrength.Of(t.Value)))
                .Select(r =>
                {
                    var team = teams[r.TeamId];
                    return new EuropeTableRowDto(
                        r.Rank, r.TeamId, team.Name, team.LogoUrl, team.Country,
                        r.Played, r.Won, r.Drawn, r.Lost, r.GoalsFor, r.GoalsAgainst, r.Points,
                        eliminated.Contains(r.TeamId));
                })
                .ToList();

            overview.Add(new EuropeOverviewDto(
                competition.Id,
                competition.Kind,
                competition.Name,
                competition.CurrentRound,
                competition.WinnerTeamId,
                competition.WinnerTeamId is { } winner ? teams.GetValueOrDefault(winner)?.Name : null,
                KnockoutBracket.DirectPlaces(ids.Count),
                KnockoutBracket.LastPlayoffPlace(ids.Count),
                table,
                matches.Select(m => m.ToDto(season.UserTeamId)).ToList()));
        }

        return overview;
    }

    public async Task<IReadOnlyList<MatchDto>> GetUserWeekAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, ct);

        if (season.UserTeamId is not { } club)
            return [];

        var week = season.CurrentWeek + 1;

        var matches = await db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Events)
            .Where(m => m.Competition.SeasonId == season.Id
                        && m.WeekNumber == week
                        && (m.HomeTeamId == club || m.AwayTeamId == club)
                        // The old post-season cup numbers its legs, not weeks.
                        && (m.Competition.Kind == CompetitionKind.League
                            || m.Competition.Kind == CompetitionKind.DomesticCup
                            || m.Competition.Kind == CompetitionKind.PromotionPlayoff
                            || Kinds.Contains(m.Competition.Kind))
                        && (m.Competition.Kind == CompetitionKind.League || m.Round != CupRound.GroupStage))
            .OrderBy(m => m.Day)
            .ToListAsync(ct);

        return matches.Select(m => m.ToDto(club)).ToList();
    }

    private async Task<Season> OwnedSeasonAsync(string userId, Guid seasonId, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seasonId, ct);

        if (season is null || season.UserId != userId)
            throw new KeyNotFoundException("Mövsüm tapılmadı.");

        return season;
    }

    private static bool IsUserMatch(Match match, Guid? userTeamId) =>
        userTeamId is not null && (match.HomeTeamId == userTeamId || match.AwayTeamId == userTeamId);
}
