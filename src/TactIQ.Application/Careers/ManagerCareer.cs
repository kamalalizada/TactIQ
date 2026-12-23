using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Careers;

/// <summary>
/// The manager's record, spell by spell. A spell opens when he takes a club
/// and closes when he is dismissed; the matches of a year are cleared at the
/// rollover, so each year's results are added to its spells first. The year
/// being played is counted live, so the career page is always up to date.
/// </summary>
public static class ManagerCareer
{
    public sealed class Spell
    {
        public Guid TeamId { get; set; }
        public string TeamName { get; set; } = "";
        public int FromYear { get; set; }
        /// <summary>His first week in charge: matches of that week and after count.</summary>
        public int FromWeek { get; set; }
        public int? ToYear { get; set; }
        /// <summary>His last week in charge, or null while he is still there.</summary>
        public int? ToWeek { get; set; }
        public int Played { get; set; }
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
    }

    /// <summary>A played match, as a spell counts it.</summary>
    public sealed record Result(Guid HomeId, Guid AwayId, int HomeGoals, int AwayGoals, int Week);

    public static List<Spell> Read(Season season)
    {
        if (string.IsNullOrEmpty(season.ManagerSpellsJson))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<Spell>>(season.ManagerSpellsJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static void Write(Season season, List<Spell> spells) =>
        season.ManagerSpellsJson = JsonSerializer.Serialize(spells);

    /// <summary>He takes a club: his spell there counts from the next week played.</summary>
    public static void Start(Season season, Team club)
    {
        var spells = Read(season);
        Close(spells, season);
        spells.Add(new Spell
        {
            TeamId = club.Id, TeamName = club.Name,
            FromYear = season.Year, FromWeek = season.CurrentWeek + 1
        });
        Write(season, spells);
    }

    /// <summary>He is dismissed: his spell ends with the week just played.</summary>
    public static void End(Season season)
    {
        var spells = Read(season);
        Close(spells, season);
        Write(season, spells);
    }

    private static void Close(List<Spell> spells, Season season)
    {
        foreach (var open in spells.Where(s => s.ToYear is null))
            (open.ToYear, open.ToWeek) = (season.Year, season.CurrentWeek);

        // A club he left before a week was played, as when the first summer's
        // free choice replaces the club the new season was opened with, was
        // never his to count.
        spells.RemoveAll(s => s.ToYear == s.FromYear && s.ToWeek < s.FromWeek);
    }

    /// <summary>Whether a spell covers the given week of the given year.</summary>
    public static bool Covers(Spell spell, int year, int week) =>
        (year > spell.FromYear || (year == spell.FromYear && week >= spell.FromWeek))
        && (spell.ToYear is null || year < spell.ToYear || (year == spell.ToYear && week <= spell.ToWeek));

    /// <summary>Adds a year's matches to the spell, those it covers.</summary>
    public static void Count(Spell spell, int year, IEnumerable<Result> results)
    {
        foreach (var r in results)
        {
            var home = r.HomeId == spell.TeamId;
            if (!home && r.AwayId != spell.TeamId || !Covers(spell, year, r.Week))
                continue;

            var (scored, conceded) = home ? (r.HomeGoals, r.AwayGoals) : (r.AwayGoals, r.HomeGoals);
            spell.Played++;
            spell.GoalsFor += scored;
            spell.GoalsAgainst += conceded;
            if (scored > conceded) spell.Won++;
            else if (scored == conceded) spell.Drawn++;
            else spell.Lost++;
        }
    }

    /// <summary>
    /// A save from before spells were kept has none: its current club is taken
    /// to have been his since the start of this year.
    /// </summary>
    private static List<Spell> WithCurrent(Season season, IReadOnlyDictionary<Guid, string> names)
    {
        var spells = Read(season);
        if (spells.Count == 0 && season.UserTeamId is { } id && names.TryGetValue(id, out var name))
            spells.Add(new Spell { TeamId = id, TeamName = name, FromYear = season.Year, FromWeek = 1 });
        return spells;
    }

    private static async Task<List<Result>> ResultsAsync(
        IAppDbContext db, Guid seasonId, IReadOnlyCollection<Guid> teams, CancellationToken ct) =>
        await db.Matches
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed
                        && (teams.Contains(m.HomeTeamId) || teams.Contains(m.AwayTeamId)))
            .Select(m => new Result(m.HomeTeamId, m.AwayTeamId, m.HomeGoals, m.AwayGoals, m.WeekNumber))
            .ToListAsync(ct);

    private static List<Spell> OfYear(List<Spell> spells, int year) =>
        spells.Where(s => s.FromYear <= year && (s.ToYear is null || s.ToYear >= year)).ToList();

    /// <summary>At the rollover: the closing year's results into the spells it covered.</summary>
    public static async Task CloseYearAsync(IAppDbContext db, Season season, IEnumerable<Team> clubs, CancellationToken ct)
    {
        var spells = WithCurrent(season, clubs.ToDictionary(c => c.Id, c => c.Name));
        var current = OfYear(spells, season.Year);
        if (current.Count == 0)
            return;

        var results = await ResultsAsync(db, season.Id, current.Select(s => s.TeamId).Distinct().ToList(), ct);
        foreach (var spell in current)
            Count(spell, season.Year, results);

        Write(season, spells);
    }

    /// <summary>The spells with this year counted so far; nothing is saved.</summary>
    public static async Task<IReadOnlyList<ManagerSpellDto>> ToDateAsync(IAppDbContext db, Season season, CancellationToken ct) =>
        (await SpellsToDateAsync(db, season, ct))
            .Select(s => new ManagerSpellDto(s.TeamName, s.FromYear, s.ToYear,
                s.Played, s.Won, s.Drawn, s.Lost, s.GoalsFor, s.GoalsAgainst))
            .ToList();

    /// <summary>The spells themselves, this year counted so far; nothing is saved.</summary>
    public static async Task<List<Spell>> SpellsToDateAsync(IAppDbContext db, Season season, CancellationToken ct)
    {
        var names = season.UserTeamId is { } id
            ? await db.Teams.Where(t => t.Id == id).ToDictionaryAsync(t => t.Id, t => t.Name, ct)
            : new Dictionary<Guid, string>();
        var spells = WithCurrent(season, names);

        var current = OfYear(spells, season.Year);
        if (current.Count > 0)
        {
            var results = await ResultsAsync(db, season.Id, current.Select(s => s.TeamId).Distinct().ToList(), ct);
            foreach (var spell in current)
                Count(spell, season.Year, results);
        }

        return spells;
    }
}
