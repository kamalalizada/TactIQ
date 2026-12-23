using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// The board of the manager's club: the goal it sets for the season, how its
/// faith in him moves, and when it runs out.
///
/// The goal follows where the club's eleven ranks in its league, so a manager
/// at a small club is asked to stay up and one at the richest to win it. The
/// first weeks are not judged, since a table is noise until then; after that
/// each league round moves the board a little, towards him when the club is
/// where it should be and away by how far it is not.
/// </summary>
public static class Board
{
    public const int StartingConfidence = 60;

    /// <summary>The first week the table is taken seriously.</summary>
    public const int FirstJudgedWeek = 8;

    public const int OnTarget = 1;
    public const int MostLostInAWeek = 3;

    /// <summary>
    /// Places below the target a club may sit without the board losing faith
    /// week by week: second in a title race is a race, not a failure. The
    /// season's end still judges the target itself.
    /// </summary>
    public const int Tolerance = 1;
    public const int InDebt = 2;

    public const int GoalMet = 15;
    public const int GoalMissed = 20;

    /// <summary>A manager below this when the season ends is dismissed.</summary>
    public const int SurvivesSeasonEndFrom = 20;

    /// <summary>
    /// What a trophy is worth to the board. The goal is set by the league, but
    /// no board sacks the manager who has just lifted a cup.
    /// </summary>
    public static int TrophyBonus(CompetitionKind kind) => kind switch
    {
        CompetitionKind.ChampionsLeague => 30,
        CompetitionKind.EuropaLeague => 25,
        CompetitionKind.ConferenceLeague => 20,
        CompetitionKind.DomesticCup => 15,
        _ => 0
    };

    /// <summary>The cups the club won with a final played this week.</summary>
    public static async Task<IReadOnlyList<CompetitionKind>> TrophiesWonAsync(
        IAppDbContext db, Guid seasonId, Guid teamId, int week, CancellationToken ct = default) =>
        await db.Matches
            .Where(m => m.Competition.SeasonId == seasonId
                        && m.Competition.Kind != CompetitionKind.League
                        && m.Competition.WinnerTeamId == teamId)
            .GroupBy(m => new { m.CompetitionId, m.Competition.Kind })
            .Where(g => g.Max(m => m.WeekNumber) == week)
            .Select(g => g.Key.Kind)
            .ToListAsync(ct);

    /// <summary>
    /// The goal for a club expected to finish here in a league this size. In a
    /// second division the clubs expected near the top are asked to go up.
    /// </summary>
    public static (BoardGoal Goal, int TargetRank) GoalFor(int expectedFinish, int teamCount, int division = 1)
    {
        var half = teamCount / 2;

        if (division > 1 && expectedFinish <= Promotion.Places)
            return (BoardGoal.Promotion, Promotion.Places);

        if (expectedFinish <= 1)
            return (BoardGoal.Title, 1);
        if (expectedFinish <= 4)
            return (BoardGoal.TopFour, 4);
        if (expectedFinish <= half)
            return (BoardGoal.TopHalf, half);
        return (BoardGoal.Survive, Math.Max(1, teamCount - 3));
    }

    /// <summary>Sets the season's goal for the manager's club.</summary>
    public static void SetGoal(Season season, Team club, int teamCount) =>
        (season.BoardGoal, season.BoardTargetRank) = GoalFor(club.ExpectedFinish, teamCount, club.Division);

    /// <summary>A manager taking a club: a new goal and a fresh start with its board.</summary>
    public static void Appoint(Season season, Team club, int teamCount)
    {
        ManagerCareer.Start(season, club);
        season.UserTeamId = club.Id;
        season.SackedBy = null;
        season.JobOffers = [];

        // A first club sets where the world starts him; the squad must be loaded.
        if (season.ManagerReputation == 0)
            season.ManagerReputation = JobMarket.Initial(club.TeamOverall);
        season.BoardConfidence = StartingConfidence;
        SetGoal(season, club, teamCount);
    }

    /// <summary>How one league round moves the board.</summary>
    public static int WeeklyChange(int rank, int targetRank, bool inDebt)
    {
        var change = rank <= targetRank ? OnTarget
            : rank <= targetRank + Tolerance ? 0
            : -Math.Min(MostLostInAWeek, rank - targetRank - Tolerance);
        return inDebt ? change - InDebt : change;
    }

    public static int SeasonEndChange(int rank, int targetRank) =>
        rank <= targetRank ? GoalMet : -GoalMissed;

    public static int Clamp(int confidence) => Math.Clamp(confidence, 0, 100);

    public static bool Dismisses(int confidence, bool seasonEnd) =>
        confidence <= 0 || (seasonEnd && confidence < SurvivesSeasonEndFrom);

    /// <summary>The manager is out: the save goes on, and he chooses a new club.</summary>
    /// <summary>
    /// The club as the manager leaves it, sacked or moving on: what he chose
    /// for it goes back to the computer's way, which names no takers and no
    /// captain and trains normally. The weeks already trained still count at
    /// the summer.
    /// </summary>
    public static void HandBack(Team club)
    {
        club.Training = InstructionLevel.Normal;
        club.CornerTakerId = null;
        club.FreeKickTakerId = null;
        club.PenaltyTakerId = null;
        club.CaptainId = null;
    }

    public static void Dismiss(Season season, Team club)
    {
        HandBack(club);
        ManagerCareer.End(season);
        season.SackedBy = club.Name;
        season.UserTeamId = null;
        season.BoardGoal = BoardGoal.None;
        season.BoardTargetRank = 0;
    }
}
