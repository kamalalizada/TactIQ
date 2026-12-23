using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>The milestones of a manager's career. Kept by name in the season's JSON, so they may be reordered.</summary>
public enum AchievementKind
{
    FirstWin,
    Matches50,
    Matches100,
    Matches250,
    Wins100,
    LeagueTitle,
    DomesticCup,
    Double,
    ChampionsLeague,
    EuropaLeague,
    ConferenceLeague,
    Promotion,
    ThreeClubs
}

/// <summary>
/// The manager's achievements: milestones of matches and wins, the trophies
/// he has won with whatever club he had at the time, a promotion, a double,
/// and a career over three clubs. Read from what the save already keeps —
/// his spells, the years' records and this year's competitions — and each
/// remembered once earned, so the news names it only once.
/// </summary>
public static class Achievements
{
    public sealed record Earned(AchievementKind Kind, int Year, int Week);

    /// <summary>What a career amounts to, for judging which milestones it has passed.</summary>
    public sealed record Facts(
        int Played,
        int Won,
        int Clubs,
        IReadOnlyCollection<(CompetitionKind Kind, int Year)> Trophies,
        bool Promoted);

    public static IReadOnlyList<AchievementKind> All { get; } = Enum.GetValues<AchievementKind>();

    /// <summary>Every milestone the facts show, in the order of the list.</summary>
    public static IReadOnlyList<AchievementKind> Of(Facts facts)
    {
        var won = facts.Trophies.Select(t => t.Kind).ToHashSet();
        var doubles = facts.Trophies
            .GroupBy(t => t.Year)
            .Any(y => y.Any(t => t.Kind == CompetitionKind.League) && y.Any(t => t.Kind == CompetitionKind.DomesticCup));

        return All.Where(kind => kind switch
        {
            AchievementKind.FirstWin => facts.Won >= 1,
            AchievementKind.Matches50 => facts.Played >= 50,
            AchievementKind.Matches100 => facts.Played >= 100,
            AchievementKind.Matches250 => facts.Played >= 250,
            AchievementKind.Wins100 => facts.Won >= 100,
            AchievementKind.LeagueTitle => won.Contains(CompetitionKind.League),
            AchievementKind.DomesticCup => won.Contains(CompetitionKind.DomesticCup),
            AchievementKind.Double => doubles,
            AchievementKind.ChampionsLeague => won.Contains(CompetitionKind.ChampionsLeague),
            AchievementKind.EuropaLeague => won.Contains(CompetitionKind.EuropaLeague),
            AchievementKind.ConferenceLeague => won.Contains(CompetitionKind.ConferenceLeague),
            AchievementKind.Promotion => facts.Promoted,
            AchievementKind.ThreeClubs => facts.Clubs >= 3,
            _ => false
        }).ToList();
    }

    public static string Title(AchievementKind kind) => kind switch
    {
        AchievementKind.FirstWin => "İlk qələbə",
        AchievementKind.Matches50 => "50 matç",
        AchievementKind.Matches100 => "100 matç",
        AchievementKind.Matches250 => "250 matç",
        AchievementKind.Wins100 => "100 qələbə",
        AchievementKind.LeagueTitle => "Liqa çempionu",
        AchievementKind.DomesticCup => "Kubok qalibi",
        AchievementKind.Double => "Dubl",
        AchievementKind.ChampionsLeague => "Avropanın zirvəsi",
        AchievementKind.EuropaLeague => "Avropa Liqası qalibi",
        AchievementKind.ConferenceLeague => "Konfrans Liqası qalibi",
        AchievementKind.Promotion => "Yüksəlmə",
        AchievementKind.ThreeClubs => "Səyyah",
        _ => kind.ToString()
    };

    public static string Description(AchievementKind kind) => kind switch
    {
        AchievementKind.FirstWin => "Menecer kimi ilk qələbəni qazan.",
        AchievementKind.Matches50 => "Bütün turnirlərdə 50 matça rəhbərlik et.",
        AchievementKind.Matches100 => "Bütün turnirlərdə 100 matça rəhbərlik et.",
        AchievementKind.Matches250 => "Bütün turnirlərdə 250 matça rəhbərlik et.",
        AchievementKind.Wins100 => "Bütün turnirlərdə 100 qələbə qazan.",
        AchievementKind.LeagueTitle => "Liqanı birinci yerdə bitir.",
        AchievementKind.DomesticCup => "Ölkə kubokunu qazan.",
        AchievementKind.Double => "Eyni mövsümdə həm liqanı, həm ölkə kubokunu qazan.",
        AchievementKind.ChampionsLeague => "Çempionlar Liqasını qazan.",
        AchievementKind.EuropaLeague => "Avropa Liqasını qazan.",
        AchievementKind.ConferenceLeague => "Konfrans Liqasını qazan.",
        AchievementKind.Promotion => "Klubu ikinci liqadan yuxarı qaldır.",
        AchievementKind.ThreeClubs => "Üç fərqli kluba rəhbərlik et.",
        _ => ""
    };

    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    public static List<Earned> Read(Season season)
    {
        if (string.IsNullOrEmpty(season.AchievementsJson))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<Earned>>(season.AchievementsJson, Json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static void Write(Season season, IEnumerable<Earned> earned) =>
        season.AchievementsJson = JsonSerializer.Serialize(earned.ToList(), Json);

    /// <summary>
    /// Adds the milestones passed since the last reading and returns them,
    /// for the news. A save from before achievements were kept has them
    /// filled in quietly the first time: nothing new to report.
    /// </summary>
    public static async Task<IReadOnlyList<Earned>> AwardAsync(
        IAppDbContext db, Season season, bool promotedNow, CancellationToken ct)
    {
        var first = season.AchievementsJson is null;
        var held = Read(season);
        var facts = await FactsAsync(db, season, ct);
        if (promotedNow)
            facts = facts with { Promoted = true };

        var fresh = Of(facts)
            .Where(kind => held.All(e => e.Kind != kind))
            .Select(kind => new Earned(kind, season.Year, season.CurrentWeek))
            .ToList();

        if (fresh.Count == 0 && !first)
            return [];

        Write(season, held.Concat(fresh));
        await db.SaveChangesAsync(ct);
        return first ? [] : fresh;
    }

    /// <summary>The career so far: his spells, and the trophies won by the club he had at the time.</summary>
    public static async Task<Facts> FactsAsync(IAppDbContext db, Season season, CancellationToken ct)
    {
        var spells = await ManagerCareer.SpellsToDateAsync(db, season, ct);

        // Past years, as their records keep them: a trophy counts if he still
        // had the club when the year closed.
        var records = await db.SeasonRecords
            .Where(r => r.SeasonId == season.Id && r.ChampionTeamId != null)
            .Select(r => new { r.Kind, r.Year, Champion = r.ChampionTeamId!.Value })
            .ToListAsync(ct);
        var trophies = records
            .Where(r => spells.Any(s => s.TeamId == r.Champion && ManagerCareer.Covers(s, r.Year, int.MaxValue)))
            .Select(r => (r.Kind, r.Year))
            .ToList();

        // This year, as soon as a competition has its winner.
        if (season.UserTeamId is { } club)
        {
            var current = await db.Competitions
                .Where(c => c.SeasonId == season.Id && c.WinnerTeamId == club)
                .Select(c => c.Kind)
                .ToListAsync(ct);
            trophies.AddRange(current.Select(kind => (kind, season.Year)));
        }

        return new Facts(
            spells.Sum(s => s.Played),
            spells.Sum(s => s.Won),
            spells.Select(s => s.TeamId).Distinct().Count(),
            trophies,
            // A play-off won is a promotion; one by a top-two finish is told at rollover.
            Promoted: trophies.Any(t => t.Kind == CompetitionKind.PromotionPlayoff)
                      || Read(season).Any(e => e.Kind == AchievementKind.Promotion));
    }
}
