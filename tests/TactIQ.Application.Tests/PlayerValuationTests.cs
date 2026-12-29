using TactIQ.Application.Seeding;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class PlayerValuationTests
{
    private const string England = "England";

    [Fact]
    public void BetterPlayersCostMore()
    {
        var good = PlayerValuation.Of(80, 25, Position.MID, England);
        var veryGood = PlayerValuation.Of(85, 25, Position.MID, England);
        var worldClass = PlayerValuation.Of(90, 25, Position.MID, England);

        Assert.True(good < veryGood);
        Assert.True(veryGood < worldClass);
    }

    [Fact]
    public void TheGapAtTheTopCostsFarMoreThanTheGapLowerDown()
    {
        // Five rating points between two ordinary players is a modest sum;
        // the same five between two of the best is a club-record fee, because
        // there are only a handful of players at that level to buy. The curve
        // climbs more slowly above 76 than below it, so the gap is several
        // times, not ten times, the one lower down.
        var lowerDown = PlayerValuation.Of(75, 25, Position.MID, England)
                        - PlayerValuation.Of(70, 25, Position.MID, England);

        var atTheTop = PlayerValuation.Of(90, 25, Position.MID, England)
                       - PlayerValuation.Of(85, 25, Position.MID, England);

        Assert.True(atTheTop > lowerDown * 4);
    }

    [Fact]
    public void TheAgreedCurveGivesTheAgreedPrice()
    {
        // €300,000 × 1.21^21 × 1.14^4 for an 80, in his prime, in midfield
        // (1.10), in the Premier League (1.10): the figure the formula was set by.
        Assert.Equal(33_600_000m, PlayerValuation.Of(80, 25, Position.MID, England));
    }

    [Fact]
    public void AYoungPlayerIsWorthMoreThanAnOlderOneOfTheSameAbility()
    {
        var prospect = PlayerValuation.Of(85, 21, Position.FWD, England);
        var inHisPrime = PlayerValuation.Of(85, 26, Position.FWD, England);
        var veteran = PlayerValuation.Of(85, 34, Position.FWD, England);

        Assert.True(prospect > inHisPrime);
        Assert.True(inHisPrime > veteran);

        // A player at the end of his career is a fraction of his prime value:
        // a buying club is paying for the seasons still to come.
        Assert.True(veteran < inHisPrime / 4);
    }

    [Fact]
    public void GoalsCostMoreThanGoalkeeping()
    {
        var keeper = PlayerValuation.Of(85, 25, Position.GK, England);
        var defender = PlayerValuation.Of(85, 25, Position.DEF, England);
        var forward = PlayerValuation.Of(85, 25, Position.FWD, England);

        Assert.True(keeper < defender);
        Assert.True(defender < forward);
    }

    [Fact]
    public void TheSamePlayerCostsMoreInARicherLeague()
    {
        decimal In(string league) => PlayerValuation.Of(80, 25, Position.MID, league);

        Assert.True(In("England") > In("Spain"));
        Assert.True(In("Spain") > In("Turkey"));
        Assert.True(In("Turkey") > In("Denmark"));

        // A second division is priced below its own top flight.
        Assert.True(In(Leagues.Key("England", 2)) < In("England"));
        Assert.True(In(Leagues.Key("France", 2)) < In("France"));
    }

    [Fact]
    public void ALeagueTheTableDoesNotNameIsPricedAtTheDefault()
    {
        Assert.Equal(
            PlayerValuation.Of(80, 25, Position.MID, null),
            PlayerValuation.Of(80, 25, Position.MID, "Nowhere"));
    }

    [Fact]
    public void NobodyIsWorthlessAndNobodyIsPricedBeyondReach()
    {
        var worst = PlayerValuation.Of(40, 38, Position.GK, Leagues.Key("France", 2));
        var best = PlayerValuation.Of(99, 24, Position.FWD, England);

        Assert.True(worst > 0);
        Assert.True(best <= 200_000_000m);
    }

    [Fact]
    public void PricesAreQuotedInRoundNumbers()
    {
        // A fee is reported as "€27.7M", never to the euro, so the stored
        // figure is round enough to print without hiding anything.
        foreach (var overall in new[] { 62, 74, 81, 88, 93 })
        {
            var value = PlayerValuation.Of(overall, 26, Position.MID, "Portugal");
            Assert.Equal(0m, value % 100_000m);
        }
    }

    [Fact]
    public void EverySeededPlayerHasASensiblePrice()
    {
        // The whole game is priced from this one formula, so a squad full of
        // free players or a reserve worth nine figures would show up here.
        Assert.All(SquadData.All, squad =>
        {
            var league = Leagues.Key(squad.Country, squad.Division);

            Assert.All(squad.Players, player =>
            {
                var value = PlayerValuation.Of(
                    player.Overall, player.Age, Enum.Parse<Position>(player.Position), league);

                Assert.InRange(value, 100_000m, 200_000_000m);
            });
        });
    }

    [Fact]
    public void AStrongClubsSquadIsWorthMoreThanAWeakOnes()
    {
        var rich = Worth("Liverpool");
        var modest = Worth("Konyaspor");

        Assert.True(rich > modest * 5);

        static decimal Worth(string club)
        {
            var squad = SquadData.All.First(squad => squad.Name == club);
            var league = Leagues.Key(squad.Country, squad.Division);

            return squad.Players.Sum(p =>
                PlayerValuation.Of(p.Overall, p.Age, Enum.Parse<Position>(p.Position), league));
        }
    }

    [Fact]
    public void APriceCeilingAllowsThroughEveryoneWhoFitsUnderIt()
    {
        // A search by price narrows on rating first, so the ceiling it works
        // out must not exclude anybody who is actually affordable — a budget
        // of five million has to find the players who cost five million,
        // wherever they play.
        foreach (var ceiling in new[] { 1_000_000m, 5_000_000m, 25_000_000m, 90_000_000m })
        {
            var highest = PlayerValuation.HighestRatingUnder(ceiling);

            // Ratings run to 99, so a ceiling that affords the very best has
            // nobody above it to cut out.
            if (highest >= 99)
                continue;

            foreach (var league in new[] { "England", "Turkey", Leagues.Key("France", 2) })
            foreach (var age in new[] { 19, 25, 31, 37 })
            foreach (var position in Enum.GetValues<Position>())
            {
                var affordable = PlayerValuation.Of(highest + 1, age, position, league) <= ceiling;

                Assert.False(
                    affordable,
                    $"A {highest + 1} at {age} ({position}, {league}) costs under {ceiling} but was cut out.");
            }
        }
    }

    [Fact]
    public void ASmallBudgetStillFindsAMarket()
    {
        // The cheapest players in the game must come back for a club with
        // little to spend, or its market reads as empty.
        var ceiling = PlayerValuation.HighestRatingUnder(2_000_000m);

        Assert.True(ceiling > 55, "A two-million budget could not afford anybody.");
    }

    [Fact]
    public void ASeedFigureNoLongerSetsThePrice()
    {
        // The game's prices are its own: a player the seed data values at
        // ninety million is priced by the formula like everybody else.
        var listed = new Player { Overall = 74, Age = 18, Position = Position.MID, MarketValue = 90_000_000m };
        var unlisted = new Player { Overall = 74, Age = 18, Position = Position.MID };

        Assert.Equal(PlayerValuation.Of(unlisted, England), PlayerValuation.Of(listed, England));
        Assert.Equal(PlayerValuation.Of(74, 18, Position.MID, England), PlayerValuation.Of(listed, England));
    }

    [Fact]
    public void AStoredMarketValueStillMovesWithTheRatingAndAgeAroundIt()
    {
        var value = 50_000_000m;

        var improved = PlayerValuation.Revalue(value, 80, 22, 83, 23, Position.FWD);
        var declined = PlayerValuation.Revalue(value, 84, 31, 82, 32, Position.FWD);

        Assert.True(improved > value, $"An improving player fell to {improved}.");
        Assert.True(declined < value, $"A declining veteran rose to {declined}.");
    }

    [Fact]
    public void APlayerWithoutAStoredMarketValueKeepsNone()
    {
        Assert.Equal(0m, PlayerValuation.Revalue(0m, 80, 22, 83, 23, Position.FWD));
    }

    [Fact]
    public void ASeededClubIsPricedInItsOwnLeague()
    {
        var teams = new TeamFactory(new Random(1)).CreateTeams(Guid.NewGuid(), SquadData.Playable.Count);
        var city = teams.Single(team => team.Name == "Manchester City");
        var haaland = city.Players.Single(p => p.Name == "Erling Haaland");

        Assert.Equal(
            PlayerValuation.Of(haaland.Overall, haaland.Age, haaland.Position, England),
            PlayerValuation.Of(haaland, city.LeagueKey));
    }
}
