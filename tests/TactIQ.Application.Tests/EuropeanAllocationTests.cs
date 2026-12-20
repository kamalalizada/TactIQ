using TactIQ.Application.Europe;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class EuropeanAllocationTests
{
    private static readonly string[] Countries =
        ["England", "Spain", "Italy", "Germany", "France", "Portugal", "Netherlands", "Turkey"];

    private static readonly string[] Thirteen =
        [.. Countries, "Belgium", "Austria", "Scotland", "Denmark", "Switzerland"];

    private static Dictionary<string, IReadOnlyList<Guid>> Rankings(IEnumerable<string> countries) =>
        countries.ToDictionary(c => c, _ => (IReadOnlyList<Guid>)Enumerable.Range(0, 18).Select(_ => Guid.NewGuid()).ToList());

    [Fact]
    public void EightLeaguesFillTheSmallerCompetitionsExactly()
    {
        var picked = EuropeanAllocation.Pick(Rankings(Countries));

        Assert.Equal(36, picked[CompetitionKind.ChampionsLeague].Count);
        Assert.Equal(24, picked[CompetitionKind.EuropaLeague].Count);
        Assert.Equal(16, picked[CompetitionKind.ConferenceLeague].Count);
        Assert.Equal(76, picked.Values.SelectMany(v => v).Distinct().Count());
    }

    [Fact]
    public void TwelveLeaguesOrMoreFillAllThreeToThirtySix()
    {
        var picked = EuropeanAllocation.Pick(Rankings(Thirteen));

        Assert.All(picked.Values, clubs => Assert.Equal(36, clubs.Count));
        Assert.Equal(108, picked.Values.SelectMany(v => v).Distinct().Count());
    }

    [Fact]
    public void PlacesFollowUefasAccessList()
    {
        Assert.Equal((5, 2, 1), EuropeanAllocation.Slots("England"));
        Assert.Equal((5, 2, 1), EuropeanAllocation.Slots("Spain"));
        Assert.Equal((4, 2, 1), EuropeanAllocation.Slots("Italy"));
        Assert.Equal((4, 2, 1), EuropeanAllocation.Slots("France"));
        Assert.Equal((3, 2, 1), EuropeanAllocation.Slots("Netherlands"));
        Assert.Equal((2, 2, 1), EuropeanAllocation.Slots("Portugal"));
        Assert.Equal((2, 1, 2), EuropeanAllocation.Slots("Scotland"));
        Assert.Equal((1, 1, 2), EuropeanAllocation.Slots("Switzerland"));
        Assert.Equal((0, 0, 0), EuropeanAllocation.Slots("Poland"));
    }

    [Fact]
    public void ALeaguesPlacesDecideWhichCompetitionItsClubsPlayIn()
    {
        var rankings = Rankings(Thirteen);
        var england = rankings["England"];
        var austria = rankings["Austria"];

        var picked = EuropeanAllocation.Pick(rankings);

        Assert.All(england.Take(5), id => Assert.Contains(id, picked[CompetitionKind.ChampionsLeague]));
        Assert.All(england.Skip(5).Take(2), id => Assert.Contains(id, picked[CompetitionKind.EuropaLeague]));
        Assert.All(austria.Take(2), id => Assert.Contains(id, picked[CompetitionKind.ChampionsLeague]));
        Assert.Contains(austria[2], picked[CompetitionKind.EuropaLeague]);
        Assert.Contains(rankings["Denmark"][0], picked[CompetitionKind.ChampionsLeague]);
    }

    [Fact]
    public void AClubTheChampionsLeagueHasNoRoomForDropsToTheEuropaLeague()
    {
        // Thirteen leagues claim 37 Champions League places; the lowest-ranked
        // league's champion is the one left over, as a qualifier would be.
        var rankings = Rankings(Thirteen);

        var picked = EuropeanAllocation.Pick(rankings);

        Assert.Contains(rankings["Switzerland"][0], picked[CompetitionKind.EuropaLeague]);
    }

    [Fact]
    public void AMissingLeaguesPlacesGoToTheNextClubsInRankingOrder()
    {
        var rankings = Rankings(Countries.Where(c => c != "Portugal"));

        var picked = EuropeanAllocation.Pick(rankings);

        Assert.Equal(36, picked[CompetitionKind.ChampionsLeague].Count);
        Assert.Equal(24, picked[CompetitionKind.EuropaLeague].Count);
        Assert.Equal(16, picked[CompetitionKind.ConferenceLeague].Count);
        Assert.Equal(76, picked.Values.SelectMany(v => v).Distinct().Count());

        // England ranks first, so its sixth club takes the first spare place.
        Assert.Contains(rankings["England"][5], picked[CompetitionKind.ChampionsLeague]);
    }

    [Fact]
    public void ALeagueWithoutPlacesSendsNobodyWhileThereIsRoom()
    {
        var rankings = Rankings(Thirteen);
        rankings["Poland"] = Enumerable.Range(0, 18).Select(_ => Guid.NewGuid()).ToList();

        var picked = EuropeanAllocation.Pick(rankings);

        Assert.Empty(picked[CompetitionKind.ChampionsLeague].Intersect(rankings["Poland"]));
    }

    [Fact]
    public void StrengthIsTheAverageOfTheStartingEleven()
    {
        var team = new Team
        {
            Players =
            [
                new Player { Overall = 80, IsStarter = true },
                new Player { Overall = 70, IsStarter = true },
                new Player { Overall = 99, IsStarter = false }
            ]
        };

        Assert.Equal(75, ClubStrength.Of(team));
        Assert.Equal(0, ClubStrength.Of(new Team()));
    }
}
