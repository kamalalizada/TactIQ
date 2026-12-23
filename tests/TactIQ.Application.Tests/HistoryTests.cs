using Microsoft.EntityFrameworkCore;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// The record books: each league's champion and top scorer, and each cup's
/// winner, written down at rollover and read back by the career and history.
/// </summary>
public class HistoryTests
{
    private static async Task ScoreAsync(CareerWorld world, Player scorer, int goals, Player? assist = null,
        MatchEventType type = MatchEventType.Goal)
    {
        var match = await world.Db.Matches.FirstAsync(m => m.CompetitionId == world.League.Id);

        for (var i = 0; i < goals; i++)
            world.Db.MatchEvents.Add(new MatchEvent
            {
                Id = Guid.NewGuid(),
                MatchId = match.Id,
                Minute = 10 + i,
                EventType = type,
                TeamId = scorer.TeamId,
                PlayerId = scorer.Id,
                AssistPlayerId = assist?.Id
            });

        await world.Db.SaveChangesAsync();
    }

    private static Player Forward(CareerWorld world, int club, int index = 0) =>
        world.Clubs[club].Players.Where(p => p.Position == Position.FWD).OrderBy(p => p.ShirtNumber).ElementAt(index);

    [Fact]
    public async Task TheLeaguesTopScorerIsWrittenDown()
    {
        using var world = new CareerWorld();
        var striker = Forward(world, 1);

        await ScoreAsync(world, striker, 3);
        await ScoreAsync(world, Forward(world, 2), 2);

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var record = Assert.Single(await world.Db.SeasonRecords.ToListAsync());
        Assert.Equal(CompetitionKind.League, record.Kind);
        Assert.Equal(striker.Name, record.TopScorerName);
        Assert.Equal(world.Clubs[1].Name, record.TopScorerTeamName);
        Assert.Equal(3, record.TopScorerGoals);
    }

    [Fact]
    public async Task OwnGoalsDoNotCountAndAssistsBreakATie()
    {
        using var world = new CareerWorld();
        var maker = world.Clubs[3].Players.First(p => p.Position == Position.MID);

        // Four own goals would lead the list if they counted.
        await ScoreAsync(world, Forward(world, 0), 4, type: MatchEventType.OwnGoal);
        await ScoreAsync(world, Forward(world, 2), 2);
        await ScoreAsync(world, Forward(world, 3), 2);
        // The Klub 2 striker also set one up, so he takes the tie.
        await ScoreAsync(world, maker, 1, assist: Forward(world, 2));

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var record = Assert.Single(await world.Db.SeasonRecords.ToListAsync());
        Assert.Equal(Forward(world, 2).Name, record.TopScorerName);
        Assert.Equal(2, record.TopScorerGoals);
    }

    [Fact]
    public async Task ASeasonWithoutGoalsRecordsNoScorer()
    {
        using var world = new CareerWorld();

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var record = Assert.Single(await world.Db.SeasonRecords.ToListAsync());
        Assert.Null(record.TopScorerName);
        Assert.Null(record.TopScorerGoals);
    }

    [Fact]
    public async Task ACupWinIsAnHonourButNotALeagueYear()
    {
        using var world = new CareerWorld();

        // The first rollover draws the country's cup for year two.
        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);
        await PlayOutAsync(world, cupWinner: world.Clubs[0].Id);
        await world.Rollover.AdvanceAsync(world.Season, new Random(2), default);

        var cup = await world.Db.SeasonRecords.SingleAsync(r => r.Kind == CompetitionKind.DomesticCup);
        Assert.Equal(2, cup.Year);
        Assert.Equal(world.Clubs[0].Id, cup.ChampionTeamId);

        var career = await world.Service.GetAsync(CareerWorld.UserId, world.Season.Id);

        Assert.All(career.History, r => Assert.Equal(CompetitionKind.League, r.Kind));
        Assert.Equal(2, career.History.Count);
        Assert.NotNull(career.Honours);
        Assert.Contains(career.Honours!, h => h.Kind == CompetitionKind.DomesticCup && h.Year == 2);
        Assert.All(career.Honours!, h => Assert.True(h.UserWon));
        // The title count stays a count of league titles.
        Assert.Equal(career.History.Count(r => r.UserWon), career.TitlesWon);
    }

    [Fact]
    public async Task TheHistoryListsLeaguesBeforeCupsNewestYearFirst()
    {
        using var world = new CareerWorld();

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);
        await PlayOutAsync(world, cupWinner: world.Clubs[1].Id);
        await world.Rollover.AdvanceAsync(world.Season, new Random(2), default);

        var history = await world.Service.GetHistoryAsync(CareerWorld.UserId, world.Season.Id);

        Assert.Equal(2, history.Competitions.Count);
        Assert.Equal(CompetitionKind.League, history.Competitions[0].Kind);
        Assert.Equal([2, 1], history.Competitions[0].Years.Select(y => y.Year));
        Assert.Equal(CompetitionKind.DomesticCup, history.Competitions[1].Kind);
        Assert.Equal(world.Clubs[1].Name, history.Competitions[1].Years.Single().ChampionTeamName);
        Assert.False(history.Competitions[1].Years.Single().UserWon);
    }

    [Fact]
    public async Task AnotherManagersHistoryIsNotVisible()
    {
        using var world = new CareerWorld();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            world.Service.GetHistoryAsync("someone-else", world.Season.Id));
    }

    [Fact]
    public async Task TheSummerNewsNamesTheLeaguesTopScorer()
    {
        using var world = new CareerWorld();
        var striker = Forward(world, 1);
        await ScoreAsync(world, striker, 3);

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var news = await world.Db.NewsItems.Where(n => n.Kind == NewsKind.Trophy).ToListAsync();
        var item = Assert.Single(news, n => n.Headline.Contains(striker.Name));
        Assert.Contains("3 qol", item.Body);
    }

    /// <summary>Plays out the new year and names the cup's winner, so it can close.</summary>
    private static async Task PlayOutAsync(CareerWorld world, Guid cupWinner)
    {
        foreach (var match in await world.Db.Matches.ToListAsync())
        {
            match.IsPlayed = true;
            match.HomeGoals = 1;
            match.AwayGoals = 0;
        }

        var league = await world.Db.Competitions.FirstAsync(c => c.Kind == CompetitionKind.League);
        league.CurrentWeek = 2 * (league.TeamCount - 1) + 1;

        foreach (var cup in await world.Db.Competitions.Where(c => c.Kind != CompetitionKind.League).ToListAsync())
            cup.WinnerTeamId = cupWinner;

        await world.Db.SaveChangesAsync();
    }
}
