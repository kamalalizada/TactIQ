using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// The manager's standing in the game and the clubs that will hire him.
///
/// Reputation is on the clubs' own scale, the average rating of a club's
/// eleven, so "who will have him" is a plain comparison: a club no stronger
/// than his reputation, give or take a point. Good years raise it and lift
/// the clubs that call; a dismissal lowers it, and the next job is a step
/// down.
/// </summary>
public static class JobMarket
{
    public const int Lowest = 50;
    public const int Highest = 95;

    /// <summary>How far above his reputation a club will still take a chance on him.</summary>
    public const int Reach = 1;

    /// <summary>Offers on the table at once.</summary>
    public const int MostOffers = 3;

    public const int GoalMet = 2;
    public const int GoalMissed = -2;
    public const int LeagueTitle = 2;
    public const int Cup = 1;
    public const int Dismissal = -3;

    public static int Clamp(int reputation) => Math.Clamp(reputation, Lowest, Highest);

    /// <summary>A manager's first club sets where the world starts him.</summary>
    public static int Initial(double clubStrength) =>
        Clamp((int)Math.Round(clubStrength, MidpointRounding.AwayFromZero));

    /// <summary>
    /// What a year does to his name: the board's goal met or missed, and
    /// every trophy the club won. A dismissal is counted when it happens.
    /// </summary>
    public static int AfterSeason(int reputation, bool goalMet, IEnumerable<CompetitionKind> won)
    {
        var change = goalMet ? GoalMet : GoalMissed;
        change += won.Sum(kind => kind == CompetitionKind.League ? LeagueTitle : Cup);
        return Clamp(reputation + change);
    }

    /// <summary>
    /// The clubs that offer him a job: those within his reach, the closest to
    /// his standing first, never the ones named in <paramref name="exclude"/>.
    /// With <paramref name="above"/> only clubs stronger than that call, as
    /// after a good year; a dismissed manager with nowhere in reach still
    /// hears from the clubs nearest to it, so the save can go on.
    /// </summary>
    public static IReadOnlyList<Guid> Offers(
        int reputation,
        IEnumerable<(Guid Id, double Strength)> clubs,
        IReadOnlyCollection<Guid> exclude,
        double? above = null)
    {
        var open = clubs.Where(c => !exclude.Contains(c.Id)).ToList();
        var inReach = open
            .Where(c => c.Strength <= reputation + Reach && (above is not { } floor || c.Strength > floor))
            .OrderBy(c => Math.Abs(c.Strength - reputation))
            .ThenBy(c => c.Id)
            .Take(MostOffers)
            .Select(c => c.Id)
            .ToList();

        if (inReach.Count > 0 || above is not null)
            return inReach;

        return open
            .OrderBy(c => Math.Abs(c.Strength - reputation))
            .ThenBy(c => c.Id)
            .Take(MostOffers)
            .Select(c => c.Id)
            .ToList();
    }

    /// <summary>
    /// Every club of the save that can hire a manager, with the strength of
    /// its eleven. Reserve teams are run by their parent clubs.
    /// </summary>
    public static async Task<List<(Guid Id, double Strength)>> ClubsAsync(
        IAppDbContext db, Guid seasonId, CancellationToken ct)
    {
        var strengths = await db.Players
            .Where(p => p.IsStarter && db.Teams.Any(t => t.Id == p.TeamId && t.SeasonId == seasonId && !t.IsReserveTeam))
            .GroupBy(p => p.TeamId)
            .Select(g => new { TeamId = g.Key, Strength = g.Average(p => (double)p.Overall) })
            .ToListAsync(ct);

        return strengths.Select(s => (s.TeamId, s.Strength)).ToList();
    }

    /// <summary>The board has let him go: his name suffers and the clubs within reach call.</summary>
    public static async Task DismissAsync(IAppDbContext db, Season season, Team club, CancellationToken ct)
    {
        Board.Dismiss(season, club);
        season.ManagerReputation = Clamp(season.ManagerReputation + Dismissal);
        season.JobOffers = [.. Offers(season.ManagerReputation, await ClubsAsync(db, season.Id, ct), [club.Id])];
    }
}
