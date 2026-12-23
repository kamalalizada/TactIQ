using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

public class Team
{
    public Guid Id { get; set; }

    public Guid SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }

    /// <summary>The league this club belongs to, which also decides who it can
    /// meet domestically.</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>The tier of the country's pyramid it plays in: 1 for the top flight.</summary>
    public int Division { get; set; } = 1;

    /// <summary>
    /// Can never be promoted to the top flight: a big club's second team, which
    /// plays in its second division as a reserve side does in Spain.
    /// </summary>
    public bool IsReserveTeam { get; set; }

    /// <summary>
    /// The key the league's money is looked up by: the country for a top-flight
    /// club, the country and tier below it.
    /// </summary>
    public string LeagueKey => Leagues.Key(Country, Division);

    /// <summary>
    /// The shape the manager wants to play, as "4-4-2". Kept on the club so a
    /// chosen line-up survives between matches; the per-match tactics record
    /// still holds whatever was actually used on the day.
    /// </summary>
    public string Formation { get; set; } = "4-4-2";

    /// <summary>The manager's standing instructions, used in every match the club plays.</summary>
    public TeamInstructions Instructions { get; set; } = new();

    /// <summary>
    /// How hard the squad trains between matches: Low saves legs and spares
    /// the veterans, High costs condition but brings the young on.
    /// </summary>
    public InstructionLevel Training { get; set; } = InstructionLevel.Normal;

    /// <summary>
    /// The players the manager has named to take corners, free kicks and
    /// penalties. Null, or a man not on the pitch, leaves it to the best
    /// player for the job, as a computer club always does.
    /// </summary>
    public Guid? CornerTakerId { get; set; }
    public Guid? FreeKickTakerId { get; set; }
    public Guid? PenaltyTakerId { get; set; }

    /// <summary>The captain the manager named; null, or a man who has left, gives the armband to the natural leader.</summary>
    public Guid? CaptainId { get; set; }

    /// <summary>Weeks this season trained hard, read at the summer's development.</summary>
    public int HeavyTrainingWeeks { get; set; }

    /// <summary>Weeks this season trained lightly, read at the summer's development.</summary>
    public int LightTrainingWeeks { get; set; }

    /// <summary>
    /// What the club can spend on transfers, in euros. Selling adds to it and
    /// buying takes from it, so a manager who wants a striker has to find the
    /// money somewhere.
    /// </summary>
    public decimal Budget { get; set; }

    /// <summary>
    /// Gate, sponsors and television together, paid each week the season is
    /// played. Wages come out of the same budget, so a squad that costs more
    /// than the club earns runs it down.
    /// </summary>
    public decimal WeeklyIncome { get; set; }

    /// <summary>Stands the club has built on to the ground it started with; see <c>Stadium</c>.</summary>
    public int Stands { get; set; }

    /// <summary>Weeks until the stand being built opens; 0 when nothing is being built.</summary>
    public int StandWeeksLeft { get; set; }

    /// <summary>The backroom staff, each 1 (ordinary) to 3 (excellent). See <c>ClubStaff</c>.</summary>
    public int FitnessStaff { get; set; } = 1;
    public int MedicalStaff { get; set; } = 1;
    public int YouthStaff { get; set; } = 1;

    /// <summary>This season's shirt sponsor deal; none until signed. See <c>Sponsorship</c>.</summary>
    public SponsorDeal SponsorDeal { get; set; }

    /// <summary>This season's money, by kind.</summary>
    public ClubLedger Ledger { get; set; } = new();

    /// <summary>Last season's, kept through the year that follows.</summary>
    public ClubLedger LastLedger { get; set; } = new();

    /// <summary>The records of the seasons already closed; see <see cref="ClubRecords"/>.</summary>
    public ClubRecords Records { get; set; } = new();

    /// <summary>
    /// Where the club's eleven ranked in its league when the season began:
    /// what the board expects, and what a finish is measured against.
    /// </summary>
    public int ExpectedFinish { get; set; }

    /// <summary>
    /// Its own players out on loan at other clubs. They still count towards the
    /// squad ceiling, so they have a place to come back to.
    /// </summary>
    public int PlayersOnLoan { get; set; }

    public List<Player> Players { get; set; } = [];

    public double AttackRating => RatingFor(
        [Position.FWD, Position.MID],
        p => (p.Shooting + p.Pace + p.Dribbling) / 3.0);

    public double DefenseRating => RatingFor(
        [Position.DEF, Position.GK, Position.MID],
        p => (p.Defending + p.Physical + p.Pace) / 3.0);

    public double TeamOverall
    {
        get
        {
            var starters = Starters();
            return starters.Count == 0 ? 0 : starters.Average(p => p.Overall);
        }
    }

    private List<Player> Starters() => Players.Where(p => p.IsStarter).ToList();

    private double RatingFor(Position[] positions, Func<Player, double> score)
    {
        var relevant = Starters().Where(p => positions.Contains(p.Position)).ToList();
        return relevant.Count == 0 ? 0 : relevant.Average(score);
    }
}
