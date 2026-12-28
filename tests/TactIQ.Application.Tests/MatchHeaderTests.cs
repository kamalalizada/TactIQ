using TactIQ.Application.Matches;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Tests;

public class MatchHeaderTests
{
    private static Match AddMatch(TransferWorld world, bool played)
    {
        var match = new Match
        {
            Id = Guid.NewGuid(),
            CompetitionId = world.Db.Competitions.Single().Id,
            WeekNumber = 1,
            HomeTeamId = world.Mine.Id,
            AwayTeamId = world.Theirs.Id,
            HomeGoals = played ? 2 : 0,
            AwayGoals = played ? 1 : 0,
            IsPlayed = played
        };
        world.Db.Matches.Add(match);
        world.Db.SaveChanges();
        return match;
    }

    [Fact]
    public async Task TheHeaderNamesTheSaveTheClubsAndWhetherItIsOver()
    {
        using var world = new TransferWorld();
        var match = AddMatch(world, played: true);

        var header = await new MatchDetailService(world.Db)
            .GetHeaderAsync(TransferWorld.UserId, match.Id, CancellationToken.None);

        Assert.Equal(world.Season.Id, header.SeasonId);
        Assert.True(header.Match.IsPlayed);
        Assert.True(header.Match.IsUserMatch);
        Assert.Equal(world.Mine.Name, header.Match.HomeTeamName);
        Assert.Equal((2, 1), (header.Match.HomeGoals, header.Match.AwayGoals));
        Assert.Empty(header.Match.Events);
    }

    [Fact]
    public async Task AnotherManagersMatchIsNotFound()
    {
        using var world = new TransferWorld();
        var match = AddMatch(world, played: false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            new MatchDetailService(world.Db).GetHeaderAsync("someone-else", match.Id, CancellationToken.None));
    }
}
