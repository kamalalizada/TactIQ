using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.DomesticCups;
using TactIQ.Application.Finances;
using TactIQ.Application.Seasons;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// Second divisions: the clubs that swap places at the end of a year, what the
/// tier below pays, the board's promotion goal and the bigger cups.
/// </summary>
public class PromotionTests
{
    private static readonly Guid[] Top = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
    private static readonly Guid[] Lower = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();

    [Fact]
    public void TheBottomThreeGoDownAndTheTopThreeComeUp()
    {
        var (down, up) = Promotion.Pick(Top, Lower, _ => true);

        Assert.Equal(Top[3..], down);
        Assert.Equal(Lower[..3], up);
    }

    [Fact]
    public void ASecondTeamCannotGoUpAndTheNextClubTakesItsPlace()
    {
        var (down, up) = Promotion.Pick(Top, Lower, id => id != Lower[1]);

        Assert.Equal([Lower[0], Lower[2], Lower[3]], up);
        Assert.Equal(3, down.Count);
    }

    [Fact]
    public void FewerMayGoUpThanThePlacesSoFewerGoDown()
    {
        var (down, up) = Promotion.Pick(Top, Lower, id => id == Lower[4]);

        Assert.Equal([Lower[4]], up);
        Assert.Equal([Top[5]], down);
    }

    [Fact]
    public async Task TheRolloverMovesClubsBetweenTheLeaguesAndDrawsThemNewFixtures()
    {
        using var world = new CareerWorld(clubCount: 6);
        var lower = await AddSecondDivisionAsync(world, reserveAt: 1);

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var moves = summary.Moves!;
        Assert.Equal(6, moves.Count);
        Assert.Equal(["Klub 3", "Klub 4", "Klub 5"], moves.Where(m => !m.Up).Select(m => m.TeamName).Order());
        // Alt 1 is a second team, so Alt 3 goes up in its place.
        Assert.Equal(["Alt 0", "Alt 2", "Alt 3"], moves.Where(m => m.Up).Select(m => m.TeamName).Order());

        var clubs = await world.Db.Teams.ToDictionaryAsync(t => t.Name);
        Assert.Equal(2, clubs["Klub 5"].Division);
        Assert.Equal(1, clubs["Alt 0"].Division);
        Assert.Equal(2, clubs["Alt 1"].Division);

        var entries = await world.Db.Competitions.Include(c => c.Entries).ToListAsync();
        var top = entries.Single(c => c.Id == world.League.Id);
        var second = entries.Single(c => c.Id == lower.Id);
        Assert.Equal(6, top.Entries.Count);
        Assert.Equal(4, second.Entries.Count);
        Assert.Contains(top.Entries, e => e.TeamId == clubs["Alt 0"].Id);
        Assert.Contains(second.Entries, e => e.TeamId == clubs["Klub 5"].Id);

        // The new year's fixtures put each club in its new league.
        var topMatches = await world.Db.Matches.Where(m => m.CompetitionId == world.League.Id).ToListAsync();
        Assert.Contains(topMatches, m => m.HomeTeamId == clubs["Alt 0"].Id || m.AwayTeamId == clubs["Alt 0"].Id);
        Assert.DoesNotContain(topMatches, m => m.HomeTeamId == clubs["Klub 5"].Id || m.AwayTeamId == clubs["Klub 5"].Id);
    }

    [Fact]
    public async Task TheSummerNewsSaysWhoWentUpAndDown()
    {
        using var world = new CareerWorld(clubCount: 6);
        await AddSecondDivisionAsync(world);

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var news = await world.Db.NewsItems.Where(n => n.Kind == NewsKind.Promotion).ToListAsync();
        var item = Assert.Single(news);
        Assert.Contains("Alt 0", item.Body);
        Assert.Contains("Klub 5", item.Body);
    }

    [Fact]
    public void AnAmbitiousSecondDivisionClubIsAskedToGoUp()
    {
        Assert.Equal((BoardGoal.Promotion, 3), Board.GoalFor(2, 24, division: 2));
        Assert.Equal((BoardGoal.TopHalf, 12), Board.GoalFor(8, 24, division: 2));
        // The top flight is unchanged.
        Assert.Equal((BoardGoal.TopFour, 4), Board.GoalFor(2, 20));
    }

    [Fact]
    public void AClubGoingUpEarnsAtTheNewLevelAndOneGoingDownCutsItsWagesWithItsIncome()
    {
        var up = TestTeamFactory.CreateWithBench("Up", 70);
        up.Country = "England";
        up.Division = 2;
        up.WeeklyIncome = 300_000m;
        var upWages = up.Players.Select(p => p.Wage = 10_000m).ToList();

        Wages.ChangeDivision(up, 1);

        Assert.Equal(1, up.Division);
        Assert.Equal(1_000_000m, up.WeeklyIncome);
        Assert.All(up.Players, p => Assert.Equal(10_000m, p.Wage));

        var down = TestTeamFactory.CreateWithBench("Down", 74);
        down.Country = "England";
        down.Division = 1;
        down.WeeklyIncome = 1_000_000m;
        foreach (var p in down.Players)
            p.Wage = 20_000m;
        var billBefore = Wages.WageBill(down.Players);

        Wages.ChangeDivision(down, 2);

        Assert.Equal(2, down.Division);
        Assert.Equal(300_000m, down.WeeklyIncome);
        Assert.All(down.Players, p => Assert.Equal(6_000m, p.Wage));
        // The bill against the income is as it was.
        Assert.Equal(billBefore / 1_000_000m, Wages.WageBill(down.Players) / down.WeeklyIncome);
    }

    [Fact]
    public void TheTierBelowPaysLessThanTheTopFlight()
    {
        var top = Wages.WeeklyFor(70, 26, "England");
        var lower = Wages.WeeklyFor(70, 26, Leagues.Key("England", 2));
        Assert.True(lower < top * 0.4m);

        Assert.Equal(
            Math.Round(PrizeMoney.ForLeaguePosition("England", 1, 20) * PrizeMoney.SecondDivisionShare / 100_000m) * 100_000m,
            PrizeMoney.ForLeaguePosition("England 2", 1, 20));
    }

    [Fact]
    public void ATableShowsEuropeAtTheTopAndMovesOnlyWhereThereIsATierToMoveTo()
    {
        var premier = new Competition { Kind = CompetitionKind.League, Country = "England", Division = 1 };
        var championship = new Competition { Kind = CompetitionKind.League, Country = "England", Division = 2 };
        var scotland = new Competition { Kind = CompetitionKind.League, Country = "Scotland", Division = 1 };
        var all = new[] { premier, championship, scotland };

        // England's access list: five, two and one; three go down to the Championship.
        Assert.Equal(new LeagueZonesDto(5, 2, 1, 0, 3), SeasonService.ZonesFor(premier, all));
        // The Championship goes to no European competition and has no tier below;
        // two go up outright and the next four play off for the third place.
        Assert.Equal(new LeagueZonesDto(0, 0, 0, 2, 0, 4), SeasonService.ZonesFor(championship, all));
        // Scotland has Europe but no second division in the game: nobody goes down.
        var (ucl, uel, uecl) = TactIQ.Application.Europe.EuropeanAllocation.Slots("Scotland");
        Assert.Equal(new LeagueZonesDto(ucl, uel, uecl, 0, 0), SeasonService.ZonesFor(scotland, all));
    }

    [Fact]
    public void ACupOfFortyFourOpensWithARoundOfThirtyTwo()
    {
        var rounds = DomesticCupFormat.Rounds(44);

        Assert.Equal(
            [CupRound.FirstRound, CupRound.RoundOf32, CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final],
            rounds);
        Assert.Equal(12, DomesticCupFormat.FirstRoundTies(44));

        // Each round in its own week, in order.
        var weeks = rounds.Select(r => DomesticCupFormat.Week(r, 44, 46)).ToList();
        Assert.Equal(weeks.Order(), weeks);
        Assert.Equal(weeks.Count, weeks.Distinct().Count());
    }

    /// <summary>
    /// A finished four-club second division under the world's league: the
    /// lower the number, the higher the club finished.
    /// </summary>
    /// <summary>A finished English second division whose table runs Alt 0, Alt 1, … in order.</summary>
    internal static async Task<Competition> AddSecondDivisionAsync(CareerWorld world, int? reserveAt = null, int count = 4)
    {
        var clubs = Enumerable.Range(0, count).Select(i => SecondDivisionClub(world.Season.Id, $"Alt {i}", 66 - i, i == reserveAt)).ToList();

        var league = new Competition
        {
            Id = Guid.NewGuid(),
            SeasonId = world.Season.Id,
            Name = "Alt Liqa",
            Country = "England",
            Division = 2,
            Kind = CompetitionKind.League,
            TeamCount = clubs.Count,
            CurrentWeek = 2 * (clubs.Count - 1) + 1,
            Entries = clubs.Select(c => new CompetitionEntry { Id = Guid.NewGuid(), TeamId = c.Id }).ToList()
        };

        world.Db.Teams.AddRange(clubs);
        world.Db.Competitions.Add(league);

        var week = 1;
        for (var home = 0; home < clubs.Count; home++)
        for (var away = 0; away < clubs.Count; away++)
        {
            if (home == away) continue;

            world.Db.Matches.Add(new Match
            {
                Id = Guid.NewGuid(),
                CompetitionId = league.Id,
                WeekNumber = week++,
                HomeTeamId = clubs[home].Id,
                AwayTeamId = clubs[away].Id,
                HomeGoals = home < away ? 2 : 0,
                AwayGoals = home < away ? 0 : 2,
                IsPlayed = true
            });
        }

        await world.Db.SaveChangesAsync();
        return league;
    }

    private static Team SecondDivisionClub(Guid seasonId, string name, int level, bool reserve)
    {
        var club = new Team
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            Name = name,
            Country = "England",
            Division = 2,
            IsReserveTeam = reserve,
            Formation = "4-4-2",
            Budget = 5_000_000m
        };

        var shirt = 1;
        foreach (var (position, count) in new[] { (Position.GK, 3), (Position.DEF, 7), (Position.MID, 6), (Position.FWD, 5) })
        {
            for (var i = 0; i < count; i++)
                club.Players.Add(new Player
                {
                    Id = Guid.NewGuid(),
                    TeamId = club.Id,
                    Name = $"{name} {position}{i}",
                    Position = position,
                    Role = position == Position.GK ? PlayerRole.GK : PlayerRole.CM,
                    ShirtNumber = shirt++,
                    Age = 20 + i * 3,
                    Nationality = "Test",
                    Overall = level - i,
                    Pace = 65, Shooting = 65, Passing = 65,
                    Dribbling = 65, Defending = 65, Physical = 65,
                    ContractYears = 3,
                    IsStarter = club.Players.Count < 11
                });
        }

        return club;
    }
}
