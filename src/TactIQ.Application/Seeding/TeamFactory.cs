using TactIQ.Application.Finances;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Seeding;

public class TeamFactory(Random? random = null) : ITeamFactory
{
    private readonly Random _random = random ?? Random.Shared;

    public bool HasLeague(string country, int division = 1) => SquadData.IsLeagueReady(country, division);

    /// <summary>Every club of one domestic league, ready to be added to a season.</summary>
    public List<Team> CreateLeagueTeams(Guid seasonId, string country, int division = 1)
    {
        var squads = SquadData.ForCountry(country, division);

        if (squads.Count == 0)
            throw new ArgumentException($"'{country}' üçün klub yoxdur.", nameof(country));

        if (!squads.All(SquadData.IsPlayable))
            throw new InvalidOperationException($"'{country}' liqasında hələ bütün klubların heyəti tam deyil.");

        return squads.Select(squad => CreateTeam(seasonId, squad)).ToList();
    }

    public List<Team> CreateTeams(Guid seasonId, int teamCount)
    {
        var available = SquadData.Playable;

        if (teamCount > available.Count)
            throw new ArgumentOutOfRangeException(nameof(teamCount), $"At most {available.Count} teams are supported.");

        return available
            .OrderBy(_ => _random.Next())
            .Take(teamCount)
            .Select(squad => CreateTeam(seasonId, squad))
            .ToList();
    }

    private static Team CreateTeam(Guid seasonId, Squad squad)
    {
        var team = new Team
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            Name = squad.Name,
            Country = squad.Country,
            Division = squad.Division,
            IsReserveTeam = squad.ReserveTeam,
            LogoUrl = squad.LogoUrl,
            Formation = squad.Formation
        };

        team.Players = squad.Players
            .Select(p => new Player
            {
                Id = Guid.NewGuid(),
                TeamId = team.Id,
                Name = p.Name,
                Position = Enum.Parse<Position>(p.Position),
                Role = Enum.Parse<PlayerRole>(p.Role),
                LineupSlot = p.LineupSlot,
                ShirtNumber = p.ShirtNumber,
                IsStarter = p.IsStarter,
                Overall = p.Overall,
                Age = p.Age,
                Nationality = p.Nationality,
                Pace = p.Pace,
                Shooting = p.Shooting,
                Passing = p.Passing,
                Dribbling = p.Dribbling,
                Defending = p.Defending,
                Physical = p.Physical,
                Diving = p.Diving,
                Handling = p.Handling,
                Kicking = p.Kicking,
                Reflexes = p.Reflexes,
                Speed = p.Speed,
                Positioning = p.Positioning,
                MarketValue = p.MarketValue ?? 0m
            })
            .ToList();

        // A club's spending power follows the squad it already has, so the rich
        // clubs of the strong leagues start the window able to buy and the rest
        // have to sell before they do.
        team.Budget = ClubFinances.StartingBudget(team.Players, team.LeagueKey);

        // Everyone is paid the going rate for his level in this league, on a
        // contract whose length follows his age, and the club earns enough to
        // cover the bill with a little over.
        foreach (var player in team.Players)
        {
            player.Wage = Wages.WeeklyFor(player, team.LeagueKey);
            player.ContractYears = Contracts.InitialYears(player.Age, player.Name);
        }

        team.WeeklyIncome = Wages.StartingIncome(Wages.WageBill(team.Players));

        return team;
    }
}
