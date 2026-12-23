using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// A club's records. A season's matches are cleared at the rollover, so what
/// they set is written into <see cref="ClubRecords"/> first; the season being
/// played is read live and set against it, so a record broken this week
/// shows this week. Transfers are kept, so record fees are read from them.
/// </summary>
public static class ClubRecordBook
{
    public sealed record Score(int For, int Against, string Opponent, int Year);

    public sealed record Scorer(string Name, int Goals, int Year);

    /// <summary>A played match, as the records need it.</summary>
    public sealed record Played(Guid HomeId, string HomeName, Guid AwayId, string AwayName, int HomeGoals, int AwayGoals);

    /// <summary>A wider margin wins; at the same margin, more goals scored.</summary>
    public static bool IsWider(Score win, Score? record) =>
        record is null
        || win.For - win.Against > record.For - record.Against
        || (win.For - win.Against == record.For - record.Against && win.For > record.For);

    /// <summary>A wider margin is heavier; at the same margin, more goals let in.</summary>
    public static bool IsHeavier(Score defeat, Score? record) =>
        record is null
        || defeat.Against - defeat.For > record.Against - record.For
        || (defeat.Against - defeat.For == record.Against - record.For && defeat.Against > record.Against);

    /// <summary>The club's widest win and heaviest defeat among these matches.</summary>
    public static (Score? Win, Score? Defeat) Extremes(Guid clubId, IEnumerable<Played> matches, int year)
    {
        Score? win = null, defeat = null;

        foreach (var m in matches)
        {
            var home = m.HomeId == clubId;
            if (!home && m.AwayId != clubId)
                continue;

            var score = home
                ? new Score(m.HomeGoals, m.AwayGoals, m.AwayName, year)
                : new Score(m.AwayGoals, m.HomeGoals, m.HomeName, year);

            if (score.For > score.Against && IsWider(score, win)) win = score;
            if (score.For < score.Against && IsHeavier(score, defeat)) defeat = score;
        }

        return (win, defeat);
    }

    public static Score? Win(ClubRecords r) =>
        r.BiggestWinYear == 0 ? null : new Score(r.BiggestWinFor, r.BiggestWinAgainst, r.BiggestWinOpponent ?? "", r.BiggestWinYear);

    public static Score? Defeat(ClubRecords r) =>
        r.HeaviestDefeatYear == 0 ? null : new Score(r.HeaviestDefeatFor, r.HeaviestDefeatAgainst, r.HeaviestDefeatOpponent ?? "", r.HeaviestDefeatYear);

    public static Scorer? TopScorer(ClubRecords r) =>
        r.TopScorerYear == 0 ? null : new Scorer(r.TopScorerName ?? "", r.TopScorerGoals, r.TopScorerYear);

    /// <summary>The better of the record and the season's: the season's must beat it outright.</summary>
    public static Score? BetterWin(Score? record, Score? season) =>
        season is not null && IsWider(season, record) ? season : record;

    public static Score? WorseDefeat(Score? record, Score? season) =>
        season is not null && IsHeavier(season, record) ? season : record;

    public static Scorer? BetterScorer(Scorer? record, Scorer? season) =>
        season is not null && (record is null || season.Goals > record.Goals) ? season : record;

    /// <summary>Writes a closed season into the club's records where it beat them.</summary>
    public static void Note(ClubRecords records, Score? win, Score? defeat, Scorer? scorer)
    {
        if (BetterWin(Win(records), win) is { } w && w == win)
            (records.BiggestWinFor, records.BiggestWinAgainst, records.BiggestWinOpponent, records.BiggestWinYear) =
                (w.For, w.Against, w.Opponent, w.Year);

        if (WorseDefeat(Defeat(records), defeat) is { } d && d == defeat)
            (records.HeaviestDefeatFor, records.HeaviestDefeatAgainst, records.HeaviestDefeatOpponent, records.HeaviestDefeatYear) =
                (d.For, d.Against, d.Opponent, d.Year);

        if (BetterScorer(TopScorer(records), scorer) is { } s && s == scorer)
            (records.TopScorerName, records.TopScorerGoals, records.TopScorerYear) = (s.Name, s.Goals, s.Year);
    }

    /// <summary>The season's played matches, every competition.</summary>
    public static async Task<List<Played>> PlayedAsync(
        IAppDbContext db, Guid seasonId, Guid? clubId, CancellationToken ct) =>
        await db.Matches
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed
                        && (clubId == null || m.HomeTeamId == clubId || m.AwayTeamId == clubId))
            .Select(m => new Played(m.HomeTeamId, m.HomeTeam.Name, m.AwayTeamId, m.AwayTeam.Name, m.HomeGoals, m.AwayGoals))
            .ToListAsync(ct);

    /// <summary>
    /// Each club's leading scorer this season, every competition: goals for the
    /// club, so a player sold in January counts for each club apart.
    /// </summary>
    public static async Task<Dictionary<Guid, Scorer>> TopScorersAsync(
        IAppDbContext db, Guid seasonId, Guid? clubId, int year, CancellationToken ct)
    {
        var goals = await db.MatchEvents
            .Where(e => e.Match.Competition.SeasonId == seasonId
                        && e.EventType == MatchEventType.Goal
                        && e.PlayerId != null
                        && (clubId == null || e.TeamId == clubId))
            .GroupBy(e => new { e.TeamId, e.PlayerId })
            .Select(g => new { g.Key.TeamId, PlayerId = g.Key.PlayerId!.Value, Goals = g.Count() })
            .ToListAsync(ct);

        var best = goals
            .GroupBy(g => g.TeamId)
            .Select(g => g.OrderByDescending(x => x.Goals).First())
            .ToList();

        var ids = best.Select(b => b.PlayerId).ToList();
        var names = await db.Players
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, ct);

        return best
            .Where(b => names.ContainsKey(b.PlayerId))
            .ToDictionary(b => b.TeamId, b => new Scorer(names[b.PlayerId], b.Goals, year));
    }

    /// <summary>At the rollover: what the closing season set, into every club's records.</summary>
    public static async Task CloseSeasonAsync(IAppDbContext db, Season season, IEnumerable<Team> clubs, CancellationToken ct)
    {
        var played = await PlayedAsync(db, season.Id, null, ct);
        var scorers = await TopScorersAsync(db, season.Id, null, season.Year, ct);

        foreach (var club in clubs)
        {
            var (win, defeat) = Extremes(club.Id, played, season.Year);
            Note(club.Records, win, defeat, scorers.GetValueOrDefault(club.Id));
        }
    }
}
