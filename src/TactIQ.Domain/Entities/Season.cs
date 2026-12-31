using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

/// <summary>
/// One save file: every competition the user is following, the clubs that play
/// in them, and which club they manage.
/// </summary>
public class Season
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public GameMode GameMode { get; set; }

    /// <summary>The club the user manages; null in God Mode.</summary>
    public Guid? UserTeamId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// How far the save has got, counted in league weeks. Each competition
    /// keeps its own week, but the transfer window is one thing for the whole
    /// save, so it is read from here rather than from whichever competition
    /// happens to be furthest along.
    /// </summary>
    public int CurrentWeek { get; set; }

    /// <summary>
    /// Which season of the career this is, counting from one. A save is not one
    /// season but a run of them: the fixtures are redrawn each year while the
    /// squads, the money and the record of what happened carry over.
    /// </summary>
    public int Year { get; set; } = 1;

    /// <summary>The board's goal for the managed club this season.</summary>
    public BoardGoal BoardGoal { get; set; }

    /// <summary>
    /// The lowest league place that meets the goal: 1 for the title, 4 for
    /// the top four, and so on. Zero when there is no goal.
    /// </summary>
    public int BoardTargetRank { get; set; }

    /// <summary>The board's faith in the manager, 0–100. At 0 he is dismissed.</summary>
    public int BoardConfidence { get; set; } = 60;

    /// <summary>
    /// The half-season in which the manager last asked the board for money
    /// (year × 2, plus 1 for the second half); 0 if he never has. See
    /// <c>BoardBudget</c>.
    /// </summary>
    public int BudgetAskedHalf { get; set; }

    /// <summary>The club the manager was last dismissed by, until he takes another.</summary>
    public string? SackedBy { get; set; }

    /// <summary>
    /// What the football world thinks of the manager, on the clubs' own scale:
    /// the average rating of the eleven he is trusted with. Zero until he
    /// takes his first club.
    /// </summary>
    public int ManagerReputation { get; set; }

    /// <summary>
    /// Clubs that have offered the manager a job: when he has been dismissed,
    /// or in the summer after a good year. Accepting one clears the list.
    /// </summary>
    public List<Guid> JobOffers { get; set; } = [];

    /// <summary>
    /// The manager's spells at his clubs, as JSON read and written by
    /// <c>ManagerCareer</c>: when each began and ended and what it brought.
    /// </summary>
    public string? ManagerSpellsJson { get; set; }

    /// <summary>
    /// The manager's achievements so far, as JSON, read and written by
    /// <c>Achievements</c>. Null in a save from before they were kept: the
    /// first reading fills it in without a word in the news.
    /// </summary>
    public string? AchievementsJson { get; set; }

    /// <summary>
    /// The academy's prospects waiting on the manager's word, as JSON, read
    /// and written by <c>AcademyIntake</c>. Drawn each summer; those he has
    /// not signed by the next are gone.
    /// </summary>
    public string? AcademyJson { get; set; }

    /// <summary>
    /// The managed club's budget at the end of each week of the year, as JSON.
    /// See <c>BudgetHistory</c>.
    /// </summary>
    public string? BudgetHistoryJson { get; set; }

    /// <summary>
    /// Players at other clubs the manager is keeping an eye on, as a JSON
    /// list of ids. See <c>Shortlist</c>. Kept across the years of the save.
    /// </summary>
    public string? ShortlistJson { get; set; }

    /// <summary>
    /// The last match the manager faced the press about. He may speak once
    /// after each of his club's matches, and only about the latest.
    /// </summary>
    public Guid? PressMatchId { get; set; }

    /// <summary>
    /// Whether the manager's live matches stop at decisive moments for him to
    /// play: a clear chance, a penalty, a shoot-out. On unless he turns it off.
    /// </summary>
    public bool DecisiveMoments { get; set; } = true;

    /// <summary>Whether the decisive moments make a sound. A setting, not shown on the match screen.</summary>
    public bool MomentSounds { get; set; } = true;

    public List<Team> Teams { get; set; } = [];
    public List<Competition> Competitions { get; set; } = [];

    /// <summary>What happened in the seasons already played.</summary>
    public List<SeasonRecord> History { get; set; } = [];

    public bool IsFinished => Competitions.Count > 0 && Competitions.All(c => c.IsFinished);
}
