using System.Text.Json;
using TactIQ.Application.Finances;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// The academy's yearly intake for the manager's club. Each summer one to
/// three boys of 16 or 17 come up, as many as the youth coach's level, for
/// the line the squad is thinnest in. They are raw — well below the first
/// team — and wait on the manager's word until the next summer: signed, a
/// boy joins the squad on a first contract; let go, he is gone.
/// </summary>
public static class AcademyIntake
{
    /// <summary>How far below the squad's standard a prospect starts, before the youth coach's touch.</summary>
    public const int Shortfall = 15;

    /// <summary>Each level of youth coach above ordinary brings boys this much better.</summary>
    public const int PerCoachLevel = 2;

    public const int FloorRating = 48;
    public const int ContractYears = 3;

    /// <summary>The shape of a balanced squad, for finding the line that needs a boy most.</summary>
    private static readonly Dictionary<Position, int> Balanced = new()
    {
        [Position.GK] = 3, [Position.DEF] = 9, [Position.MID] = 9, [Position.FWD] = 5
    };

    public sealed record Prospect(
        Guid Id, string Name, Position Position, PlayerRole Role, int Age, string Nationality, int Overall,
        int Pace, int Shooting, int Passing, int Dribbling, int Defending, int Physical);

    /// <summary>How many boys come up: one for each level of youth coach.</summary>
    public static int CountFor(int youthStaff) => Math.Clamp(youthStaff, ClubStaff.Ordinary, ClubStaff.Excellent);

    /// <summary>This summer's boys for the club, each for the line it is thinnest in at the time.</summary>
    public static List<Prospect> Draw(Team club, Random random)
    {
        var standard = club.Players.Count > 0 ? (int)Math.Round(club.Players.Average(p => p.Overall)) : 70;
        var have = Balanced.Keys.ToDictionary(line => line, line => club.Players.Count(p => p.Position == line));
        var nationality = club.Players
            .GroupBy(p => p.Nationality)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? club.Country;

        var prospects = new List<Prospect>();
        for (var i = 0; i < CountFor(club.YouthStaff); i++)
        {
            var line = Balanced
                .OrderByDescending(b => b.Value - have[b.Key])
                .ThenBy(_ => random.Next())
                .First().Key;
            have[line]++;

            var overall = Math.Max(FloorRating,
                standard - Shortfall + PerCoachLevel * (club.YouthStaff - ClubStaff.Ordinary) + random.Next(0, 5));
            var boy = new Player { Position = line, Overall = overall };
            YouthAcademy.GiveAttributes(boy, overall, random);

            prospects.Add(new Prospect(
                Guid.NewGuid(), YouthAcademy.Name(random), line, RoleOf(line), random.Next(16, 18), nationality, overall,
                boy.Pace, boy.Shooting, boy.Passing, boy.Dribbling, boy.Defending, boy.Physical));
        }
        return prospects;
    }

    /// <summary>A prospect signed: a squad player on a first contract, with the first free shirt from 30 up.</summary>
    public static Player Sign(Team club, Prospect boy) => new()
    {
        Id = Guid.NewGuid(),
        TeamId = club.Id,
        Name = boy.Name,
        Position = boy.Position,
        Role = boy.Role,
        Age = boy.Age,
        Nationality = boy.Nationality,
        Overall = boy.Overall,
        Pace = boy.Pace,
        Shooting = boy.Shooting,
        Passing = boy.Passing,
        Dribbling = boy.Dribbling,
        Defending = boy.Defending,
        Physical = boy.Physical,
        ShirtNumber = FreeShirt(club),
        IsStarter = false,
        LineupSlot = 0,
        Condition = 100,
        Wage = Wage(club, boy),
        ContractYears = ContractYears
    };

    public static decimal Wage(Team club, Prospect boy) => Wages.WeeklyFor(boy.Overall, boy.Age, club.LeagueKey);

    public static int FreeShirt(Team club)
    {
        var taken = club.Players.Select(p => p.ShirtNumber).ToHashSet();
        return Enumerable.Range(30, 70).Concat(Enumerable.Range(1, 29)).First(n => !taken.Contains(n));
    }

    private static PlayerRole RoleOf(Position line) => line switch
    {
        Position.GK => PlayerRole.GK,
        Position.DEF => PlayerRole.CB,
        Position.MID => PlayerRole.CM,
        _ => PlayerRole.ST
    };

    public static List<Prospect> Read(Season season)
    {
        if (string.IsNullOrEmpty(season.AcademyJson))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<Prospect>>(season.AcademyJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static void Write(Season season, IEnumerable<Prospect> prospects) =>
        season.AcademyJson = JsonSerializer.Serialize(prospects.ToList());
}
