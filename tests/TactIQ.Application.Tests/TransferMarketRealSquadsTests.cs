using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Seeding;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit.Abstractions;

namespace TactIQ.Application.Tests;

/// <summary>
/// The computer's market over a summer and a winter with every real squad in
/// the game: busy enough to change the league, never so busy that a club is
/// broken by it, and quick enough to run inside a week's simulation.
/// </summary>
public class TransferMarketRealSquadsTests(ITestOutputHelper output)
{
    private static readonly string[] Countries =
    [
        "England", "Spain", "Italy", "Germany", "France", "Netherlands", "Portugal",
        "Turkey", "Belgium", "Scotland", "Austria", "Switzerland", "Denmark"
    ];

    [Fact]
    public async Task AWindowOfBusinessLeavesEveryClubWhole()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(),
            UserId = "manager-1",
            Name = "Market",
            GameMode = GameMode.GodMode,
            CreatedAt = DateTime.UtcNow,
            CurrentWeek = 1
        };

        var factory = new TeamFactory(new Random(3));
        var clubs = Countries.SelectMany(c => factory.CreateLeagueTeams(season.Id, c)).ToList();

        db.Seasons.Add(season);
        db.Teams.AddRange(clubs);
        db.SeasonRecords.Add(new SeasonRecord
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Year = 2026, CompetitionName = "Liqa", RecordedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var strengthBefore = clubs.ToDictionary(c => c.Id, c => c.Players.Where(p => p.IsStarter).Average(p => p.Overall));
        var linesBefore = clubs.ToDictionary(
            c => c.Id, c => Enum.GetValues<Position>().ToDictionary(l => l, l => c.Players.Count(p => p.Position == l)));
        var runner = new TransferMarketRunner(db);
        var random = new Random(8);
        const int length = 38;

        var clock = Stopwatch.StartNew();
        await runner.RunWeekAsync(season, length, random, default);
        var summerTime = clock.Elapsed;
        var summer = await db.Transfers.CountAsync();

        season.CurrentWeek = TransferWindowRules.WinterOpensAt(length);
        await runner.RunWeekAsync(season, length, random, default);
        season.CurrentWeek++;
        await runner.RunWeekAsync(season, length, random, default);
        var winter = await db.Transfers.CountAsync() - summer;

        var moves = await db.Transfers.ToListAsync();
        var buyers = moves.Select(m => m.ToTeamId).Distinct().Count();
        var crossBorder = moves.Count(m =>
            clubs.Single(c => c.Id == m.FromTeamId).Country != clubs.Single(c => c.Id == m.ToTeamId).Country);
        var biggest = moves.OrderByDescending(m => m.Amount).Take(5).ToList();

        output.WriteLine($"summer {summer} in {summerTime.TotalSeconds:F1}s, winter {winter}, clubs that bought {buyers} of {clubs.Count}, across borders {crossBorder}");
        foreach (var m in biggest)
            output.WriteLine($"  {m.PlayerName}: {m.FromTeamName} -> {m.ToTeamName} {m.Amount / 1_000_000m:F1}m");

        var buyersAfter = clubs.Where(c => moves.Any(m => m.ToTeamId == c.Id)).ToList();
        output.WriteLine($"buyers' starting eleven {buyersAfter.Average(c => strengthBefore[c.Id]):F2} -> {buyersAfter.Average(c => c.Players.Where(p => p.IsStarter).Average(p => p.Overall)):F2}");

        // Busy: most clubs do something over a year, as real ones do.
        Assert.InRange(summer, clubs.Count / 3, clubs.Count * 2);
        Assert.True(winter > 0);

        // Nobody changes clubs twice in a window, and no fee runs away.
        Assert.All(moves.GroupBy(m => (m.PlayerId, m.Window)), g => Assert.Single(g));
        Assert.All(moves, m => Assert.True(m.Amount < 200_000_000m, $"{m.PlayerName} {m.Amount}"));

        // Whole: every club within the squad limits, never sold below a line's
        // floor (a few seeded squads start under one, and may only grow), with
        // an eleven and money it actually has.
        foreach (var club in clubs)
        {
            Assert.InRange(club.Players.Count, Math.Min(SquadLimits.MinimumSquad, 17), SquadLimits.MaximumSquad);
            foreach (var line in Enum.GetValues<Position>())
                Assert.True(
                    club.Players.Count(p => p.Position == line) >= Math.Min(SquadLimits.FloorFor(line), linesBefore[club.Id][line]),
                    $"{club.Name} {line}");
            Assert.Equal(11, club.Players.Count(p => p.IsStarter));
            Assert.True(club.Budget >= 0, club.Name);
        }

        // Buying clubs come out stronger, on average.
        Assert.True(buyersAfter.Average(c => c.Players.Where(p => p.IsStarter).Average(p => p.Overall))
                    > buyersAfter.Average(c => strengthBefore[c.Id]));

        // Quick enough to sit inside a simulated week.
        Assert.True(summerTime < TimeSpan.FromSeconds(20), $"summer took {summerTime.TotalSeconds:F1}s");
    }
}
