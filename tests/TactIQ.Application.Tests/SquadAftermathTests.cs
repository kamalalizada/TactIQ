using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class SquadAftermathTests
{
    private static Player Player(int condition = 100) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Test",
        Position = Position.MID,
        Overall = 75,
        Age = 25,
        Condition = condition
    };

    [Fact]
    public void AKnockKeepsAPlayerOutForMoreThanOneWeek()
    {
        // A four-match injury recovered three times a week was gone before the
        // manager ever saw it, because a season runs three leagues at once.
        var player = Player();

        SquadAftermath.Apply([player], [Aftermath(player, injured: true)]);

        var weeksOut = player.MatchesInjured;
        Assert.True(weeksOut >= 1);

        SquadAftermath.RecoverWeek([player]);

        Assert.Equal(weeksOut - 1, player.MatchesInjured);
    }

    [Fact]
    public void ASendingOffCarriesABan()
    {
        var player = Player();

        SquadAftermath.Apply([player], [Aftermath(player, sentOff: true)]);

        Assert.True(player.MatchesSuspended > 0);
        Assert.False(player.IsAvailable);
    }

    [Fact]
    public void ARunOfBookingsEarnsABanOfItsOwn()
    {
        var player = Player();

        for (var match = 0; match < EngineConstants.YellowCardsForBan; match++)
            SquadAftermath.Apply([player], [Aftermath(player, yellowCards: 1)]);

        Assert.True(player.MatchesSuspended > 0);
        Assert.True(player.YellowCards < EngineConstants.YellowCardsForBan);
    }

    [Fact]
    public void BansAndKnocksTickDownAWeekAtATime()
    {
        var player = Player();
        player.MatchesInjured = 3;
        player.MatchesSuspended = 2;

        SquadAftermath.RecoverWeek([player]);

        Assert.Equal(2, player.MatchesInjured);
        Assert.Equal(1, player.MatchesSuspended);
    }

    [Fact]
    public void RecoveryNeverRunsPastZero()
    {
        var player = Player();

        for (var week = 0; week < 5; week++)
            SquadAftermath.RecoverWeek([player]);

        Assert.Equal(0, player.MatchesInjured);
        Assert.Equal(0, player.MatchesSuspended);
        Assert.True(player.IsAvailable);
    }

    [Fact]
    public void ATiredPlayerGetsSomeConditionBackEachWeek()
    {
        var player = Player(condition: 60);

        SquadAftermath.RecoverWeek([player]);

        Assert.True(player.Condition > 60);
        Assert.True(player.Condition <= 100);
    }

    [Fact]
    public void ConditionNeverClimbsPastFull()
    {
        var player = Player(condition: 98);

        SquadAftermath.RecoverWeek([player]);
        SquadAftermath.RecoverWeek([player]);

        Assert.Equal(100, player.Condition);
    }

    [Theory]
    [InlineData(40, 86)]
    [InlineData(60, 91)]
    [InlineData(90, 98)]
    public void AWeekRestoresThreeQuartersOfWhatIsMissing(int condition, int expected)
    {
        var player = Player(condition: condition);

        SquadAftermath.RecoverWeek([player]);

        Assert.Equal(expected, player.Condition);
    }

    [Fact]
    public void AnUnrotatedElevenStaysPlayableOnceAWeekButNotTwice()
    {
        // Ninety minutes costs an ordinary player about forty.
        const int match = 40;

        var weekly = 100;
        for (var week = 0; week < 38; week++)
            weekly = SquadAftermath.Recovered(Math.Max(40, weekly - match), 7);

        var twice = 100;
        for (var week = 0; week < 38; week++)
        {
            twice = SquadAftermath.Recovered(Math.Max(40, twice - match), 4);
            twice = SquadAftermath.Recovered(Math.Max(40, twice - match), 3);
        }

        Assert.InRange(weekly, 84, 92);
        Assert.InRange(twice, 60, 72);
    }

    [Fact]
    public void AHeavilyUsedPlayerStaysPlayable()
    {
        // Condition has a floor: a player run into the ground is weak, not
        // unusable for the rest of the season.
        var player = Player();

        SquadAftermath.Apply([player], [Aftermath(player, condition: 0)]);

        Assert.True(player.Condition >= 40);
    }

    private static PlayerAftermath Aftermath(
        Player player,
        int condition = 90,
        int yellowCards = 0,
        bool sentOff = false,
        bool injured = false) =>
        new(player.Id, condition, injured, sentOff, yellowCards);
}

public class DailyRecoveryTests
{
    private static Player Player(int condition) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Test",
        Position = Position.MID,
        Overall = 75,
        Age = 25,
        Condition = condition,
        MatchesSuspended = 1,
        MatchesInjured = 2
    };

    [Fact]
    public void ADayOfRestGivesBackLessThanAWeek()
    {
        var oneDay = Player(40);
        var threeDays = Player(40);

        SquadAftermath.RecoverDays([oneDay], 1);
        SquadAftermath.RecoverDays([threeDays], 3);

        Assert.True(oneDay.Condition > 40);
        Assert.True(threeDays.Condition > oneDay.Condition);
        Assert.True(threeDays.Condition < SquadAftermath.Recovered(40, 7));
    }

    [Fact]
    public void RestingDoesNotShortenABanOrAnInjury()
    {
        var player = Player(40);

        SquadAftermath.RecoverDays([player], 3);

        Assert.Equal(1, player.MatchesSuspended);
        Assert.Equal(2, player.MatchesInjured);
    }

    [Fact]
    public void ConditionNeverPassesFull()
    {
        var player = Player(99);

        SquadAftermath.RecoverDays([player], 3);

        Assert.Equal(100, player.Condition);
    }

    [Fact]
    public void TheWeeklyTickShortensBansWithoutRestoringCondition()
    {
        var player = Player(40);

        SquadAftermath.TickWeek([player]);

        Assert.Equal(0, player.MatchesSuspended);
        Assert.Equal(1, player.MatchesInjured);
        Assert.Equal(40, player.Condition);
    }
}
