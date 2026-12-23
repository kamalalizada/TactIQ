using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// Each team instruction must change matches the way it claims to, and cost
/// something for what it gives. Matches here have no computer manager, so the
/// instructions set are the ones played.
/// </summary>
public class InstructionTests
{
    private const int Matches = 300;

    private sealed record Totals(
        double Shots,
        double ShotsAgainst,
        double XgPerShot,
        double XgPerShotAgainst,
        double Possession,
        double Fouls,
        double FlankShare,
        double StaminaLeft,
        double Attacks);

    private static Totals Play(Action<TeamInstructions> home, Action<Team>? shapeAway = null, int seed = 4)
    {
        var engine = new MatchEngine(new Random(seed));
        double shots = 0, against = 0, xg = 0, xgAgainst = 0, possession = 0, fouls = 0, flank = 0, attacks = 0, stamina = 0;

        for (var i = 0; i < Matches; i++)
        {
            var awayTeam = TestTeamFactory.CreateWithBench("A", 78);
            shapeAway?.Invoke(awayTeam);
            var h = engine.CreateSide(TestTeamFactory.CreateWithBench("H", 78), true, TacticalStyle.Balanced);
            var a = engine.CreateSide(awayTeam, false, TacticalStyle.Balanced);
            home(h.Instructions);

            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
                engine.PlayMinute(h, a, minute);

            shots += h.Stats.Shots;
            against += a.Stats.Shots;
            xg += h.Stats.Xg;
            xgAgainst += a.Stats.Xg;
            possession += h.Stats.Possession;
            fouls += h.Stats.Fouls;
            flank += h.Stats.AttacksByLane[(int)Lane.Left] + h.Stats.AttacksByLane[(int)Lane.Right];
            attacks += h.Stats.AttacksByLane.Sum();
            stamina += h.OnPitch.Average(p => p.Stamina);
        }

        return new Totals(
            shots / Matches,
            against / Matches,
            xg / Math.Max(1, shots),
            xgAgainst / Math.Max(1, against),
            possession / Matches,
            fouls / Matches,
            flank / Math.Max(1, attacks),
            stamina / Matches,
            attacks / Matches);
    }

    private static readonly Totals Baseline = Play(_ => { });

    [Fact]
    public void HighPressingWinsTheBallBackButTiresTheLegsAndFouls()
    {
        var press = Play(i => i.Pressing = InstructionLevel.High);

        Assert.True(press.Possession > Baseline.Possession + 1, $"possession {press.Possession:F1} vs {Baseline.Possession:F1}");
        Assert.True(press.ShotsAgainst < Baseline.ShotsAgainst, $"shots against {press.ShotsAgainst:F1} vs {Baseline.ShotsAgainst:F1}");
        Assert.True(press.StaminaLeft < Baseline.StaminaLeft - 2, $"stamina {press.StaminaLeft:F1} vs {Baseline.StaminaLeft:F1}");
        Assert.True(press.Fouls > Baseline.Fouls * 1.1, $"fouls {press.Fouls:F1} vs {Baseline.Fouls:F1}");

        var sitOff = Play(i => i.Pressing = InstructionLevel.Low);
        Assert.True(sitOff.StaminaLeft > Baseline.StaminaLeft + 2);
    }

    [Fact]
    public void AHighTempoAttacksMoreButMakesWorseChances()
    {
        var fast = Play(i => i.Tempo = InstructionLevel.High);
        var slow = Play(i => i.Tempo = InstructionLevel.Low);

        // Tempo's promise is more attacks. Not every one ends in a shot, and no
        // manager here replaces a man whom tempo's tired legs strain, so the
        // shots it adds are fewer than the attacks: more, but by less.
        Assert.True(fast.Attacks > Baseline.Attacks * 1.05, $"attacks {fast.Attacks:F1} vs {Baseline.Attacks:F1}");
        Assert.True(fast.Shots > Baseline.Shots, $"shots {fast.Shots:F1} vs {Baseline.Shots:F1}");
        Assert.True(fast.XgPerShot < Baseline.XgPerShot, $"xG/shot {fast.XgPerShot:F3} vs {Baseline.XgPerShot:F3}");
        Assert.True(slow.Shots < Baseline.Shots);
        Assert.True(slow.XgPerShot > Baseline.XgPerShot);
        Assert.True(slow.Possession > fast.Possession);
    }

    [Fact]
    public void WidthDecidesWhereTheAttacksGo()
    {
        var wide = Play(i => i.Width = InstructionLevel.High);
        var narrow = Play(i => i.Width = InstructionLevel.Low);

        Assert.True(wide.FlankShare > Baseline.FlankShare + 0.04, $"flanks {wide.FlankShare:P0} vs {Baseline.FlankShare:P0}");
        Assert.True(narrow.FlankShare < Baseline.FlankShare - 0.04, $"flanks {narrow.FlankShare:P0} vs {Baseline.FlankShare:P0}");
    }

    [Fact]
    public void AHighLineIsCaughtOutByPaceAndADeepOneIsNot()
    {
        static void Quick(Team team)
        {
            foreach (var p in team.Players.Where(p => p.Position == Position.FWD))
                p.Pace = 96;
        }

        var high = Play(i => i.DefensiveLine = InstructionLevel.High, Quick);
        var deep = Play(i => i.DefensiveLine = InstructionLevel.Low, Quick);

        Assert.True(high.XgPerShotAgainst > deep.XgPerShotAgainst * 1.1,
            $"xG/shot against: high line {high.XgPerShotAgainst:F3}, deep {deep.XgPerShotAgainst:F3}");
        Assert.True(high.Possession > deep.Possession, "a high line should keep more of the ball");
    }

    [Fact]
    public void GoingDirectGivesTheBallAway()
    {
        var direct = Play(i => i.Directness = InstructionLevel.High);
        var shortPassing = Play(i => i.Directness = InstructionLevel.Low);

        Assert.True(direct.Possession < Baseline.Possession - 1);
        Assert.True(shortPassing.Possession > Baseline.Possession + 1);
        Assert.True(direct.XgPerShot < shortPassing.XgPerShot);
    }

    [Fact]
    public void TheClubsInstructionsAreTheOnesPlayed()
    {
        var team = TestTeamFactory.CreateWithBench("H", 75);
        team.Instructions.Pressing = InstructionLevel.High;
        team.Instructions.Width = InstructionLevel.Low;

        var side = new MatchEngine(new Random(1)).CreateSide(team, true, TacticalStyle.Balanced);
        Assert.Equal(InstructionLevel.High, side.Instructions.Pressing);
        Assert.Equal(InstructionLevel.Low, side.Instructions.Width);

        // The match works on its own copy: changing it mid-game leaves the club's orders alone.
        side.Instructions.Pressing = InstructionLevel.Low;
        Assert.Equal(InstructionLevel.High, team.Instructions.Pressing);
    }

    [Fact]
    public void TheComputerSetsItsTeamUpForTheOpponent()
    {
        var engine = new MatchEngine(new Random(2));
        var strong = engine.CreateSide(TestTeamFactory.CreateWithBench("S", 86), true, TacticalStyle.Balanced);
        var weak = engine.CreateSide(TestTeamFactory.CreateWithBench("W", 72), false, TacticalStyle.Balanced);

        Assert.Equal(InstructionLevel.High, AiManager.InstructionsFor(strong, weak).Pressing);
        Assert.Equal(InstructionLevel.Low, AiManager.InstructionsFor(weak, strong).DefensiveLine);

        // Behind late on, it presses and quickens.
        engine.HandToComputer(weak, strong);
        strong.Goals = 1;
        weak.Manager!.Act(weak, strong, AiManager.ChaseFromMinute);
        Assert.Equal(InstructionLevel.High, weak.Instructions.Tempo);
        Assert.Equal(InstructionLevel.High, weak.Instructions.Pressing);
    }
}

public class InstructionStorageTests
{
    private const string UserId = "manager-1";

    [Fact]
    public async Task TheManagersInstructionsAreKeptOnTheClub()
    {
        var db = TestDbContext.Create();
        var service = new Seasons.SeasonService(
            db, new Scheduling.RoundRobinScheduleGenerator(), new Seeding.TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new Standings.StandingsCalculator(), new Statistics.StatisticsCalculator());
        var summary = await service.CreateAsync(UserId, new Seasons.CreateSeasonRequest("Orders", GameMode.GodMode, null));

        var season = db.Seasons.Single(s => s.Id == summary.Id);
        var club = db.Teams.First(t => t.SeasonId == season.Id);
        season.UserTeamId = club.Id;
        await db.SaveChangesAsync();

        var orders = new Seasons.TeamInstructionsDto(
            InstructionLevel.High, InstructionLevel.Low, InstructionLevel.High, InstructionLevel.Low, InstructionLevel.Normal);
        var dto = await service.SetInstructionsAsync(UserId, season.Id, orders);

        Assert.Equal(orders, dto.Instructions);
        db.ChangeTracker.Clear();
        var stored = db.Teams.Single(t => t.Id == club.Id).Instructions;
        Assert.Equal(InstructionLevel.High, stored.Pressing);
        Assert.Equal(InstructionLevel.Low, stored.Tempo);
        Assert.Equal(InstructionLevel.Low, stored.DefensiveLine);

        // A level the game does not know is turned away, in Azerbaijani.
        var bad = orders with { Width = (InstructionLevel)7 };
        var error = await Assert.ThrowsAsync<ArgumentException>(() => service.SetInstructionsAsync(UserId, season.Id, bad));
        Assert.Contains("səviyyəsi", error.Message);
    }
}
