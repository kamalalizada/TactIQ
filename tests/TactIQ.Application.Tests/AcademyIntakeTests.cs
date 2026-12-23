using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// Each summer the academy sends the manager's club one to three boys, as
/// many as the youth coach's level, for its thinnest line; he signs them or
/// lets them go.
/// </summary>
public class AcademyIntakeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheYouthCoachDecidesHowManyBoysComeUp(int level)
    {
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.YouthStaff = level;

        Assert.Equal(level, AcademyIntake.Draw(club, new Random(4)).Count);
    }

    [Fact]
    public void BoysAreSixteenOrSeventeenAndWellBelowTheFirstTeam()
    {
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.YouthStaff = ClubStaff.Excellent;
        var standard = (int)Math.Round(club.Players.Average(p => p.Overall));
        var best = standard - AcademyIntake.Shortfall + AcademyIntake.PerCoachLevel * 2 + 4;

        for (var seed = 0; seed < 50; seed++)
            foreach (var boy in AcademyIntake.Draw(club, new Random(seed)))
            {
                Assert.InRange(boy.Age, 16, 17);
                Assert.InRange(boy.Overall, AcademyIntake.FloorRating, Math.Max(AcademyIntake.FloorRating, best));
                Assert.True(boy.Overall < standard);
            }
    }

    [Fact]
    public void BoysOfOneSummerAreNotAllAlike()
    {
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.YouthStaff = ClubStaff.Excellent;

        var ratings = Enumerable.Range(0, 30)
            .SelectMany(seed => AcademyIntake.Draw(club, new Random(seed)))
            .Select(b => b.Overall)
            .ToHashSet();

        Assert.True(ratings.Count >= 4, $"only {ratings.Count} distinct ratings");
    }

    [Fact]
    public void AWeakClubsBoysStillMeetTheFloor()
    {
        var club = TestTeamFactory.CreateWithBench("Small", 55);

        foreach (var boy in AcademyIntake.Draw(club, new Random(1)))
            Assert.True(boy.Overall >= AcademyIntake.FloorRating);
    }

    [Fact]
    public void TheFirstBoyIsForTheThinnestLine()
    {
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        // Fill the outfield lines and leave a single goalkeeper, so the keepers
        // are furthest from a balanced squad (3 GK, 9 DEF, 9 MID, 5 FWD).
        foreach (var keeper in club.Players.Where(p => p.Position == Position.GK).Skip(1).ToList())
            club.Players.Remove(keeper);
        foreach (var line in new[] { Position.DEF, Position.DEF, Position.DEF, Position.DEF, Position.MID, Position.MID, Position.FWD })
            club.Players.Add(new Player { Id = Guid.NewGuid(), Position = line, Overall = 75, Nationality = "England" });

        var boy = AcademyIntake.Draw(club, new Random(2))[0];

        Assert.Equal(Position.GK, boy.Position);
        Assert.Equal(PlayerRole.GK, boy.Role);
    }

    [Fact]
    public void ASignedBoyTakesTheFirstFreeShirtFromThirtyOnAFirstContract()
    {
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.Players.First().ShirtNumber = 30;
        var boy = AcademyIntake.Draw(club, new Random(3))[0];

        var player = AcademyIntake.Sign(club, boy);

        Assert.Equal(31, player.ShirtNumber);
        Assert.Equal(AcademyIntake.ContractYears, player.ContractYears);
        Assert.Equal(Wages.WeeklyFor(boy.Overall, boy.Age, club.LeagueKey), player.Wage);
        Assert.False(player.IsStarter);
        Assert.Equal(club.Id, player.TeamId);
        Assert.Equal(boy.Name, player.Name);
        Assert.Equal(boy.Overall, player.Overall);
    }

    [Fact]
    public async Task SigningABoyPutsHimInTheSquadAndTakesHimOffTheList()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());
        var boys = AcademyIntake.Draw(club, new Random(5));
        boys.AddRange(AcademyIntake.Draw(club, new Random(6)));
        AcademyIntake.Write(season, boys);
        await db.SaveChangesAsync();
        var before = club.Players.Count;

        Assert.Equal(boys.Count, (await office.GetAsync("u", season.Id)).Academy!.Count);

        var office2 = await office.DecideProspectAsync("u", season.Id, boys[0].Id, sign: true);

        Assert.Equal(before + 1, db.Players.Count(p => p.TeamId == club.Id));
        Assert.Contains(db.Players, p => p.TeamId == club.Id && p.Name == boys[0].Name);
        Assert.DoesNotContain(office2.Academy!, b => b.Id == boys[0].Id);
        Assert.Equal(boys.Count - 1, office2.Academy!.Count);
    }

    [Fact]
    public async Task LettingABoyGoLeavesTheSquadAlone()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());
        var boys = AcademyIntake.Draw(club, new Random(7));
        AcademyIntake.Write(season, boys);
        await db.SaveChangesAsync();
        var before = db.Players.Count(p => p.TeamId == club.Id);

        var after = await office.DecideProspectAsync("u", season.Id, boys[0].Id, sign: false);

        Assert.Equal(before, db.Players.Count(p => p.TeamId == club.Id));
        Assert.Empty(after.Academy!);

        var gone = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => office.DecideProspectAsync("u", season.Id, boys[0].Id, sign: true));
        Assert.Equal("Bu gənc artıq akademiyada deyil.", gone.Message);
    }

    [Fact]
    public async Task AFullSquadHasNoRoomForABoy()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());
        var shirt = 60;
        while (club.Players.Count < SquadLimits.MaximumSquad)
        {
            var filler = new Player
            {
                Id = Guid.NewGuid(), TeamId = club.Id, Name = $"Filler {shirt}", Position = Position.MID,
                Role = PlayerRole.CM, Overall = 60, Age = 25, Nationality = "England", ShirtNumber = shirt++
            };
            club.Players.Add(filler);
            db.Players.Add(filler);
        }
        var boys = AcademyIntake.Draw(club, new Random(8));
        AcademyIntake.Write(season, boys);
        await db.SaveChangesAsync();

        var full = await Assert.ThrowsAsync<InvalidOperationException>(
            () => office.DecideProspectAsync("u", season.Id, boys[0].Id, sign: true));

        Assert.StartsWith("Heyət doludur", full.Message);
        Assert.Single(AcademyIntake.Read(season));
    }

    [Fact]
    public async Task TheSummerBringsTheManagersClubItsBoys()
    {
        using var world = new CareerWorld();
        world.Clubs[0].YouthStaff = 2;
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var boys = AcademyIntake.Read(world.Season);
        Assert.Equal(2, boys.Count);
        Assert.All(boys, b => Assert.InRange(b.Age, 16, 17));
    }

    private static async Task<(TestDbContext Db, Season Season, Team Club)> OfficeAsync()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 3, Year = 2, BoardConfidence = 60
        };
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.SeasonId = season.Id;
        club.Country = "England";
        club.Budget = 10_000_000m;
        club.WeeklyIncome = 400_000m;
        season.UserTeamId = club.Id;
        var league = new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League,
            Country = "England", Division = 1, TeamCount = 20
        };
        league.Entries.Add(new CompetitionEntry { Id = Guid.NewGuid(), CompetitionId = league.Id, TeamId = club.Id });

        db.Seasons.Add(season);
        db.Teams.Add(club);
        db.Competitions.Add(league);
        await db.SaveChangesAsync();
        return (db, season, club);
    }
}
