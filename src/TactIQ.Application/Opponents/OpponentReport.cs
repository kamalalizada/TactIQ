using TactIQ.Application.Europe;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Opponents;

/// <summary>A player in the opponent's expected eleven, in the job he will do.</summary>
public record OpponentPlayerDto(PlayerDto Player, PlayerRole PlayedRole);

/// <summary>One of the opponent's recent results, from their side: "W", "D" or "L".</summary>
public record RecentResultDto(Guid MatchId, string OpponentName, bool Home, int GoalsFor, int GoalsAgainst, string Outcome);

public record OpponentScorerDto(Guid PlayerId, string Name, int Goals);

/// <summary>
/// What the manager knows before his next match: the opponent's plan as their
/// manager would set it against the manager's current eleven, who is missing,
/// how they have been doing, and what in the engine that means.
/// </summary>
public record OpponentReportDto(
    Guid MatchId,
    string CompetitionName,
    int Week,
    int Day,
    bool UserIsHome,
    Guid TeamId,
    string TeamName,
    string? LogoUrl,
    string Formation,
    TacticalStyle Style,
    TeamInstructionsDto Instructions,
    IReadOnlyList<OpponentPlayerDto> Eleven,
    IReadOnlyList<PlayerDto> Absent,
    IReadOnlyList<RecentResultDto> Recent,
    IReadOnlyList<OpponentScorerDto> Scorers,
    int MeetingsWon,
    int MeetingsDrawn,
    int MeetingsLost,
    IReadOnlyList<string> Notes,
    TeamInstructionsDto OwnInstructions);

/// <summary>
/// Reads the opponent's plan the way the computer manager makes it
/// (<see cref="AiManager.PrepareMatch"/>), and turns it and the two elevens
/// into notes. Every note names an effect the engine really applies; the
/// figures are the engine's own constants.
/// </summary>
public static class OpponentReport
{
    /// <summary>Pace edge, in points, of their forwards over the manager's back line worth a warning.</summary>
    public const double PaceWarning = AiManager.PaceThreatGap;

    /// <summary>Aerial edge, in points, worth a note about set pieces.</summary>
    public const double AerialEdge = 4.0;

    /// <summary>Average condition of their eleven below which they are called tired.</summary>
    public const int TiredBelow = 85;

    /// <summary>
    /// Days of rest between now, the end of the current week, and a match on
    /// the given week and day, counted as the week's loop counts them: the
    /// rest before each playing slot up to the match, and a full week for each
    /// week wholly in between. A match left over from a week already played
    /// (the manager's own, waiting to be played live) has had its rest.
    /// </summary>
    public static int RestDays(int currentWeek, int week, int day)
    {
        if (week <= currentWeek)
            return 0;

        var slots = SeasonCalendar.EuropeDays.Append(SeasonCalendar.LeagueDay).Where(d => d <= day);
        return slots.Sum(SeasonCalendar.RestDaysBefore) + 7 * Math.Max(0, week - currentWeek - 1);
    }

    /// <summary>Their eleven and plan for the match, as their manager would set them on the day.</summary>
    public static MatchSide Plan(Team opponent, bool opponentIsHome, Team own)
    {
        var theirs = MatchEngine.PreviewSide(opponent, opponentIsHome);
        var ours = MatchEngine.PreviewSide(own, !opponentIsHome);
        new AiManager(new Random(0)).PrepareMatch(theirs, ours);
        return theirs;
    }

    /// <summary>
    /// The notes, from the players as the manager sees them: an unscouted
    /// player's attributes are the estimate the rest of the game shows.
    /// </summary>
    public static List<string> Notes(
        MatchSide plan,
        IReadOnlyList<PlayerDto> theirEleven,
        IReadOnlyList<PlayerDto> ourEleven)
    {
        var notes = new List<string>();
        var i = plan.Instructions;

        notes.Add(plan.Style switch
        {
            TacticalStyle.Defensive => "Özlərini zəif sayırlar və geri çəkilib oynayacaqlar.",
            TacticalStyle.Attacking => "Özlərini güclü sayırlar və hücuma gedəcəklər.",
            _ => "Qüvvələr yaxındır, balanslı oynayacaqlar."
        });

        if (i.Pressing == InstructionLevel.High)
            notes.Add($"Presinq edəcəklər: topu tez geri alırlar, amma {Percent(InstructionEffects.PressingStamina)} tez yorulur " +
                      $"və {Percent(InstructionEffects.PressingFouls)} çox fol edirlər. Son dəqiqələrdə ayaqları ağırlaşır.");

        if (i.DefensiveLine == InstructionLevel.Low)
            notes.Add($"Müdafiə xətti dərində olacaq: arxada {Percent(InstructionEffects.LineCompactness)} sıxdırlar, " +
                      "topu isə daha çox sizə verəcəklər.");

        if (i.Width == InstructionLevel.High)
            notes.Add("Cinahlardan oynayacaqlar: hücumlarının çoxu kənardan gəlir və daha çox topu cərimə meydançasına ötürürlər.");
        else if (i.Width == InstructionLevel.Low)
            notes.Add("Cinah oyunçuları yoxdur, mərkəzdən oynayacaqlar.");

        var theirPace = Average(theirEleven.Where(p => p.Position == Position.FWD), p => p.Pace);
        var ourPace = Average(ourEleven.Where(p => p.Position == Position.DEF), p => p.Pace);
        if (theirPace is { } tp && ourPace is { } op && tp - op >= PaceWarning)
            notes.Add($"Hücumçuları müdafiənizdən sürətlidir ({tp:0} və {op:0}). " +
                      "Yüksək müdafiə xətti bu matçda arxanızda boşluq açır.");

        var theirAir = Aerial(theirEleven);
        var ourAir = Aerial(ourEleven);
        if (theirAir - ourAir >= AerialEdge)
            notes.Add("Havada sizdən güclüdürlər: künc və cərimə zərbələrində təhlükəlidirlər.");
        else if (ourAir - theirAir >= AerialEdge)
            notes.Add("Havada siz güclüsünüz: künc və cərimə zərbələri sizin fürsətinizdir.");

        var condition = plan.OnPitch.Select(p => (double)p.Source.Condition).DefaultIfEmpty(100).Average();
        if (condition < TiredBelow)
            notes.Add($"Oyunçuları yorğundur: ilk 11-in orta kondisiyası {condition:0}.");

        return notes;
    }

    /// <summary>The engine's set-piece measure (the weights of Lanes.AerialScore): the four best in the air, keepers aside.</summary>
    private static double Aerial(IEnumerable<PlayerDto> eleven) =>
        eleven.Where(p => p.Position != Position.GK)
            .Select(p => p.Physical * 0.70 + p.Shooting * 0.15 + p.Defending * 0.15)
            .OrderByDescending(s => s)
            .Take(4)
            .DefaultIfEmpty(0)
            .Average();

    private static double? Average(IEnumerable<PlayerDto> players, Func<PlayerDto, int> value)
    {
        var list = players.Select(value).ToList();
        return list.Count == 0 ? null : list.Average();
    }

    private static string Percent(double share) => $"{share * 100:0}%";
}
