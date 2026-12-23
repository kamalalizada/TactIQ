using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class ClubStaffTests
{
    [Fact]
    public void ABetterFitnessCoachBringsConditionBackFaster()
    {
        var ordinary = SquadAftermath.Recovered(50, 3, fitnessLevel: 1);
        var good = SquadAftermath.Recovered(50, 3, fitnessLevel: 2);
        var excellent = SquadAftermath.Recovered(50, 3, fitnessLevel: 3);

        Assert.Equal(SquadAftermath.Recovered(50, 3), ordinary);
        Assert.True(ordinary < good && good < excellent, $"{ordinary} {good} {excellent}");
    }

    [Fact]
    public void EachClubRecoversAtItsOwnCoachsPace()
    {
        var ours = Guid.NewGuid();
        var theirs = Guid.NewGuid();
        var a = new Player { Id = Guid.NewGuid(), Name = "A", TeamId = ours, Condition = 50 };
        var b = new Player { Id = Guid.NewGuid(), Name = "B", TeamId = theirs, Condition = 50 };

        SquadAftermath.RecoverDays([a, b], 3, teamId => teamId == ours ? 3 : 1);

        Assert.True(a.Condition > b.Condition);
    }

    [Theory]
    [InlineData(10, 1, 10)]
    [InlineData(10, 2, 9)]
    [InlineData(10, 3, 7)]
    [InlineData(1, 3, 1)]
    public void ABetterPhysioShortensInjuries(int weeks, int level, int expected) =>
        Assert.Equal(expected, ClubStaff.InjuryWeeks(weeks, level));

    [Fact]
    public void ABetterYouthCoachGrowsTheYoungFaster()
    {
        int Growth(int level)
        {
            var random = new Random(11);
            var total = 0;
            for (var i = 0; i < 400; i++)
            {
                var player = new Player { Id = Guid.NewGuid(), Name = "Y", Age = 18, Overall = 65, Position = Position.MID };
                total += PlayerDevelopment.Advance(player, random, youthStaff: level).Delta;
            }
            return total;
        }

        var ordinary = Growth(1);
        var excellent = Growth(3);

        // Seventy in a hundred gain a point more, give or take the draws.
        Assert.InRange(excellent - ordinary, 200, 360);
    }

    [Fact]
    public void AYouthCoachDoesNothingForTheGrownUps()
    {
        var a = new Player { Id = Guid.NewGuid(), Name = "A", Age = 27, Overall = 75, Position = Position.MID };
        var b = new Player { Id = Guid.NewGuid(), Name = "B", Age = 27, Overall = 75, Position = Position.MID };

        PlayerDevelopment.Advance(a, new Random(5), youthStaff: 1);
        PlayerDevelopment.Advance(b, new Random(5), youthStaff: 3);

        Assert.Equal(a.Overall, b.Overall);
    }

    /// <summary>A club with this many weeks of its €1M income in the bank.</summary>
    private static Team Club(decimal weeks) => new() { Name = "C", WeeklyIncome = 1_000_000m, Budget = weeks * 1_000_000m };

    private static int[] Staff(Team t) => [t.FitnessStaff, t.MedicalStaff, t.YouthStaff];

    [Theory]
    // The top third (6 of 18) with money to spare hires good staff, and excellent when rich.
    [InlineData(6, 30, 2)]
    [InlineData(6, 50, 3)]
    // Below the top third only a rich club hires better than ordinary.
    [InlineData(7, 49, 1)]
    [InlineData(7, 60, 2)]
    // A club short of money keeps ordinary staff, however high it aims.
    [InlineData(1, 19, 1)]
    [InlineData(1, -5, 1)]
    public void TheComputerHiresStaffByAmbitionAndMoney(int expectedFinish, int weeks, int level)
    {
        var club = Club(weeks);

        ClubStaff.SetForComputer(club, expectedFinish, leagueSize: 18);

        Assert.Equal([level, level, level], Staff(club));
    }

    [Fact]
    public void AClubWithNoIncomeYetKeepsOrdinaryStaff()
    {
        var club = new Team { Name = "New", Budget = 50_000_000m };

        ClubStaff.SetForComputer(club, expectedFinish: 1, leagueSize: 18);

        Assert.Equal([1, 1, 1], Staff(club));
    }
}
