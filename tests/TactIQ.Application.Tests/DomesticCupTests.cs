using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.DomesticCups;
using TactIQ.Application.Europe;
using TactIQ.Application.Finances;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>The shape of a country's cup, its draw, and what winning it is worth.</summary>
public class DomesticCupTests
{
    [Theory]
    [InlineData(20, 4, 16)]
    [InlineData(18, 2, 16)]
    [InlineData(16, 0, 16)]
    [InlineData(12, 4, 8)]
    public void TheWeakestClubsOpenTheCupUntilTheFieldIsAPowerOfTwo(int clubs, int ties, int mainField)
    {
        Assert.Equal(ties, DomesticCupFormat.FirstRoundTies(clubs));
        Assert.Equal(mainField, DomesticCupFormat.MainField(clubs));
    }

    [Fact]
    public void TheRoundsFollowFromTheField()
    {
        Assert.Equal(
            [CupRound.FirstRound, CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final],
            DomesticCupFormat.Rounds(20));
        Assert.Equal([CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final],
            DomesticCupFormat.Rounds(16));
        Assert.Equal([CupRound.FirstRound, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final],
            DomesticCupFormat.Rounds(12));
        Assert.Null(DomesticCupFormat.After(CupRound.Final, 20));
    }

    [Fact]
    public void NoCupRoundFallsInAEuropeanWeek()
    {
        const int length = 38;
        var european = Enumerable.Range(1, SeasonCalendar.MaxMatchdays).Select(SeasonCalendar.LeaguePhaseWeek).ToHashSet();
        foreach (var round in new[] { CupRound.KnockoutPlayoff, CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final })
        {
            var (first, second) = SeasonCalendar.KnockoutWeeks(round, length);
            european.Add(first);
            if (second is { } s) european.Add(s);
        }

        var weeks = DomesticCupFormat.Rounds(20).Select(r => DomesticCupFormat.Week(r, 20, length)).ToList();

        Assert.All(weeks, w => Assert.DoesNotContain(w, european));
        Assert.Equal(weeks.OrderBy(w => w), weeks);
        Assert.Equal(length - 1, weeks[^1]);
    }

    [Fact]
    public void TheOpeningRoundIsPlayedByTheWeakestClubsOnly()
    {
        var seeded = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList();

        var cup = DomesticCupService.Create(Guid.NewGuid(), "England", seeded, 38, new Random(3));

        Assert.Equal("FA Cup", cup.Name);
        Assert.Equal(CompetitionKind.DomesticCup, cup.Kind);
        Assert.Equal(CupRound.FirstRound, cup.CurrentRound);
        Assert.Equal(20, cup.Entries.Count);
        Assert.Equal(4, cup.Matches.Count);

        var playing = cup.Matches.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).ToHashSet();
        Assert.Equal(seeded.Skip(12).ToHashSet(), playing);
        Assert.All(cup.Matches, m =>
        {
            Assert.Equal(4, m.WeekNumber);
            Assert.Equal(DomesticCupFormat.Day, m.Day);
            Assert.NotNull(m.TieId);
            Assert.Null(m.Leg);
        });
    }

    [Fact]
    public void ACupWinnerTakesTheFirstEuropaLeaguePlaceUnlessTheLeagueSentHimFurther()
    {
        // Every league in the game, so no competition has to be topped up.
        var countries = new[] { "England", "Spain", "Italy", "Germany", "France", "Netherlands", "Portugal",
            "Belgium", "Turkey", "Austria", "Scotland", "Denmark", "Switzerland" };
        var ranking = countries.ToDictionary(
            c => c, _ => (IReadOnlyList<Guid>)Enumerable.Range(0, 18).Select(_ => Guid.NewGuid()).ToList());
        var england = ranking["England"];

        // Fifteenth in the league, but he won the cup.
        var picked = EuropeanAllocation.Pick(ranking, new Dictionary<string, Guid> { ["England"] = england[14] });
        Assert.Contains(england[14], picked[CompetitionKind.EuropaLeague]);
        Assert.All(england.Take(5), id => Assert.Contains(id, picked[CompetitionKind.ChampionsLeague]));
        Assert.DoesNotContain(england[14], picked[CompetitionKind.ChampionsLeague]);
        // The league's own Europa League places start one later.
        Assert.Contains(england[5], picked[CompetitionKind.EuropaLeague]);

        // The champion won the cup too: his Europa League place passes down.
        var doubled = EuropeanAllocation.Pick(ranking, new Dictionary<string, Guid> { ["England"] = england[0] });
        var plain = EuropeanAllocation.Pick(ranking);
        Assert.Equal(plain[CompetitionKind.EuropaLeague], doubled[CompetitionKind.EuropaLeague]);
    }

    [Fact]
    public void ASecondDivisionCupWinnerGoesToTheEuropaLeague()
    {
        var countries = new[] { "England", "Spain", "Italy", "Germany", "France", "Netherlands", "Portugal",
            "Belgium", "Turkey", "Austria", "Scotland", "Denmark", "Switzerland" };
        var ranking = countries.ToDictionary(
            c => c, _ => (IReadOnlyList<Guid>)Enumerable.Range(0, 18).Select(_ => Guid.NewGuid()).ToList());

        // A Championship club, not in the top flight's table.
        var championshipClub = Guid.NewGuid();
        var picked = EuropeanAllocation.Pick(ranking, new Dictionary<string, Guid> { ["England"] = championshipClub });

        Assert.Contains(championshipClub, picked[CompetitionKind.EuropaLeague]);
    }

    [Fact]
    public void ACupRunPaysMoreEachRoundAndMostWhereTheLeagueIsSmall()
    {
        var rounds = new[] { CupRound.FirstRound, CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal };
        var pay = rounds.Select(r => PrizeMoney.ForDomesticCupRound("England", r)).ToList();
        Assert.Equal(pay.OrderBy(p => p), pay);
        Assert.True(PrizeMoney.ForDomesticCupRound("England", CupRound.Final, won: true)
                    > PrizeMoney.ForDomesticCupRound("England", CupRound.Final));

        // Worth less than the league title, in every country.
        var run = rounds.Sum(r => PrizeMoney.ForDomesticCupRound("Denmark", r))
                  + PrizeMoney.ForDomesticCupRound("Denmark", CupRound.Final, won: true);
        Assert.True(run < PrizeMoney.ForLeaguePosition("Denmark", 1, 12));
    }

    [Fact]
    public async Task ANewSeasonDrawsACupForEveryLeagueAndTheWinnerGoesToEuropeNextYear()
    {
        var db = TestDbContext.Create();
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());
        var summary = await service.CreateAsync("manager-1", new CreateSeasonRequest("Cups", GameMode.GodMode, null));

        var leagues = await db.Competitions.AsNoTracking()
            .Where(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.League).ToListAsync();
        var cups = await db.Competitions.AsNoTracking().Include(c => c.Entries)
            .Where(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.DomesticCup).ToListAsync();

        // One cup a country, open to its second division too.
        Assert.Equal(leagues.Select(l => l.Country).Distinct().OrderBy(c => c), cups.Select(c => c.Country).OrderBy(c => c));
        Assert.All(cups, cup => Assert.Equal(leagues.Where(l => l.Country == cup.Country).Sum(l => l.TeamCount), cup.Entries.Count));

        // Finish the season by hand; the Scottish cup goes to a club the
        // league would not send to Europe.
        foreach (var match in await db.Matches.Where(m => m.Competition.SeasonId == summary.Id).ToListAsync())
        {
            match.HomeGoals = 1;
            match.AwayGoals = 0;
            match.IsPlayed = true;
        }

        var scotland = await db.Competitions.Include(c => c.Entries)
            .FirstAsync(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.League && c.Country == "Scotland" && c.Division == 1);
        var table = new StandingsCalculator();
        var scottishIds = scotland.Entries.Select(e => e.TeamId).ToList();
        var order = table.Calculate(
                await db.Teams.AsNoTracking().Where(t => scottishIds.Contains(t.Id)).ToListAsync(),
                await db.Matches.AsNoTracking().Where(m => m.CompetitionId == scotland.Id).ToListAsync())
            .Select(r => r.TeamId).ToList();
        var underdog = order[^1];

        foreach (var competition in await db.Competitions.Include(c => c.Entries).Where(c => c.SeasonId == summary.Id).ToListAsync())
        {
            if (competition.Kind == CompetitionKind.League)
                competition.CurrentWeek = competition.TotalWeeks + 1;
            else if (competition is { Kind: CompetitionKind.DomesticCup, Country: "Scotland" })
                competition.WinnerTeamId = underdog;
            else
                competition.WinnerTeamId = competition.Entries[0].TeamId;
        }
        await db.SaveChangesAsync();

        var season = await db.Seasons.FirstAsync(s => s.Id == summary.Id);
        await new SeasonRollover(db, new RoundRobinScheduleGenerator(), table).AdvanceAsync(season, new Random(1), default);

        var uel = await db.Competitions.AsNoTracking().Include(c => c.Entries)
            .FirstAsync(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.EuropaLeague);
        Assert.Contains(uel.Entries, e => e.TeamId == underdog);

        // Next season's cups are drawn afresh and nobody has won them yet.
        var fresh = await db.Competitions.AsNoTracking()
            .Where(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.DomesticCup).ToListAsync();
        Assert.Equal(cups.Count, fresh.Count);
        Assert.All(fresh, c => Assert.Null(c.WinnerTeamId));
    }
}
