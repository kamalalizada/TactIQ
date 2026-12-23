using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>A player as the match sees them: their ratings degrade as they tire,
/// so the same man is worth less at 85 minutes than at kick-off.</summary>
public class MatchPlayer(Player player)
{
    public Guid Id { get; } = player.Id;
    public string Name { get; } = player.Name;
    /// <summary>
    /// The line they are playing in today. That follows the job, not the
    /// player: a centre-back put in goal is the keeper, and a winger pushed up
    /// front is counted among the forwards.
    /// </summary>
    public Position Position =>
        PlayedRole == NaturalRole ? player.Position : RoleFitness.LineOf(PlayedRole);
    public int ShirtNumber { get; } = player.ShirtNumber;

    /// <summary>Where the manager placed them, which decides the job they fill.</summary>
    public int LineupSlot { get; } = player.LineupSlot;

    /// <summary>The job the spot they were placed on asks of them, if placed by hand.</summary>
    public PlayerRole? LineupRole { get; } = player.LineupRole;

    /// <summary>The role this player is best at.</summary>
    public PlayerRole NaturalRole { get; } = player.Role;

    /// <summary>
    /// The role they have been asked to fill today. It starts as their own and
    /// changes only when a manager fields them somewhere else.
    /// </summary>
    public PlayerRole PlayedRole { get; set; } = player.Role;

    /// <summary>What survives of their ability in the role they are playing.</summary>
    public double RoleFit => RoleFitness.For(NaturalRole, PlayedRole);

    public bool OnPitch { get; set; } = player.IsStarter;
    public bool SentOff { get; private set; }
    public bool Injured { get; private set; }

    /// <summary>Taken off by his manager; he cannot come back on.</summary>
    public bool SubbedOff { get; set; }
    public int YellowCards { get; private set; }

    /// <summary>Remaining condition, 0-100. Starts at whatever the player brought
    /// into the match, so a tired man fades sooner.</summary>
    public double Stamina { get; private set; } = player.Condition;

    private readonly Player _source = player;

    public int Pace => Degraded(_source.Pace);
    public int Shooting => Degraded(_source.Shooting);
    public int Passing => Degraded(_source.Passing);
    public int Dribbling => Degraded(_source.Dribbling);
    public int Defending => Degraded(_source.Defending);
    public int Physical => Degraded(_source.Physical);

    /// <summary>
    /// How well he keeps goal tonight. A keeper tires like anybody else, and a
    /// tired one gets to fewer shots.
    /// </summary>
    public int Goalkeeping => Degraded(_source.Goalkeeping);
    /// <summary>Their rating in the role they are playing, not in the abstract.</summary>
    public int Overall => Math.Max(1, (int)Math.Round(_source.Overall * RoleFit));

    /// <summary>Their rating at their best, regardless of where they are playing.</summary>
    public int NaturalOverall => _source.Overall;

    public Player Source => _source;

    /// <summary>What this player did in this match, counted as it happens.</summary>
    public PlayerStatLine Stats { get; } = new() { PlayerId = player.Id, TeamId = player.TeamId };

    /// <summary>
    /// Tiredness costs at most 25% of an attribute, and a strong player burns
    /// through it more slowly. Playing out of position costs a further share,
    /// so a full-back asked to play up front is weaker in every department,
    /// and form and morale move every attribute a little either way.
    /// </summary>
    private int Degraded(int attribute)
    {
        var freshness = Freshness(Stamina);
        return Math.Max(1, (int)Math.Round(attribute * freshness * RoleFit * Spirit * Talk));
    }

    /// <summary>What survives of a player's attributes at this condition, 0–100.</summary>
    public static double Freshness(double condition) => 0.75 + 0.25 * (condition / 100.0);

    /// <summary>
    /// What he would bring to a role from the kick-off, before the match tires
    /// him further: his rating in that role, worn down by the condition he
    /// arrives in. The computer compares this when it picks between a tired
    /// starter and a fresher deputy.
    /// </summary>
    public double ReadinessFor(PlayerRole role) =>
        _source.Overall * RoleFitness.For(NaturalRole, role) * Freshness(_source.Condition);

    /// <summary>
    /// What his form and morale do to every attribute tonight: up to 5% either
    /// way, 1.0 for a player at the neutral mark. See <c>PlayerSpirit</c>.
    /// </summary>
    public double Spirit { get; } = PlayerSpirit.Factor(player.Form, player.Morale);

    /// <summary>What the half-time talk did for him: 1.0 until it is given. See <see cref="HalfTimeTalk"/>.</summary>
    public double Talk { get; set; } = 1.0;

    public void Drain(double baseCost)
    {
        // Physical players last longer; the fittest lose roughly half as much.
        var resistance = 0.7 + 0.6 * (1 - _source.Physical / 100.0);
        Stamina = Math.Max(0, Stamina - baseCost * resistance);
    }

    /// <summary>Returns true when this is a second yellow, which sends the player off.</summary>
    public bool Book()
    {
        YellowCards++;
        Stats.YellowCards++;
        if (YellowCards < 2)
            return false;

        SendOff();
        return true;
    }

    public void SendOff()
    {
        SentOff = true;
        Stats.RedCards++;
        OnPitch = false;
    }

    /// <summary>What he went off with; None unless <see cref="Injured"/>.</summary>
    public InjuryKind InjuryKind { get; private set; }

    public void Injure(InjuryKind kind = InjuryKind.Knock)
    {
        Injured = true;
        InjuryKind = kind;
        OnPitch = false;
    }
}
