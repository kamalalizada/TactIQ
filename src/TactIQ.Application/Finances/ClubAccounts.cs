using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Europe;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Finances;

/// <summary>
/// The weekly books: every club takes its income and pays its players, and
/// every home club takes the gate of the matches it has played since. Run
/// once for each week the season is played.
/// </summary>
public class ClubAccounts(IAppDbContext db)
{
    public async Task PayWeekAsync(Guid seasonId, CancellationToken ct)
    {
        var bills = await db.Players
            .Where(p => p.Team.SeasonId == seasonId)
            .GroupBy(p => p.TeamId)
            .Select(g => new { TeamId = g.Key, Bill = g.Sum(p => p.Wage) })
            .ToDictionaryAsync(x => x.TeamId, x => x.Bill, ct);

        var clubs = await db.Teams.Where(t => t.SeasonId == seasonId).ToListAsync(ct);
        var seasonWeek = await db.Seasons
            .Where(s => s.Id == seasonId)
            .Select(s => s.CurrentWeek)
            .FirstOrDefaultAsync(ct);

        foreach (var club in clubs)
        {
            // The sponsor's offers close: a club that has not chosen takes the sure sum.
            if (club.SponsorDeal == SponsorDeal.None && seasonWeek >= Sponsorship.Deadline)
                Sponsorship.Sign(club, SponsorDeal.Fixed);

            var income = Gate.Weekly(club.WeeklyIncome);
            var wages = bills.GetValueOrDefault(club.Id);
            var staff = ClubStaff.WeeklyBill(club);
            club.Budget += income - wages - staff;
            club.Ledger.Income += income;
            club.Ledger.Wages += wages;
            club.Ledger.Staff += staff;
        }

        await TakeGatesAsync(seasonId, clubs.ToDictionary(c => c.Id), ct);
    }

    /// <summary>
    /// Takes the gate of any match not yet paid. The rollover calls it, so the
    /// manager's own last match, played live after the final week was booked,
    /// is not lost.
    /// </summary>
    public async Task TakeGatesAsync(Guid seasonId, CancellationToken ct)
    {
        var clubs = await db.Teams.Where(t => t.SeasonId == seasonId).ToDictionaryAsync(t => t.Id, ct);
        await TakeGatesAsync(seasonId, clubs, ct);
    }

    /// <summary>
    /// Pays every played match whose gate has not been taken: this week's,
    /// and the manager's own if he played it live after the week was booked.
    /// </summary>
    private async Task TakeGatesAsync(Guid seasonId, Dictionary<Guid, Team> clubs, CancellationToken ct)
    {
        var unpaid = await db.Matches
            .Include(m => m.Competition)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed && m.GateReceipts == null)
            .ToListAsync(ct);
        if (unpaid.Count == 0)
            return;

        var leagues = await db.Competitions
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct);
        var seasonWeeks = SeasonCalendar.Length(leagues);
        var leagueSize = leagues
            .Where(c => c.Country is not null)
            .ToDictionary(c => (c.Country!, c.Division), c => c.TeamCount);

        PayWinBonuses(unpaid, clubs, leagueSize);

        var form = await LeagueFormAsync(seasonId, ct);

        // The strength of each eleven, on the clubs' own scale.
        var strength = await db.Players
            .Where(p => p.Team.SeasonId == seasonId && p.IsStarter)
            .GroupBy(p => p.TeamId)
            .Select(g => new { TeamId = g.Key, Strength = g.Average(p => (double)p.Overall) })
            .ToDictionaryAsync(x => x.TeamId, x => x.Strength, ct);

        foreach (var match in unpaid)
        {
            // A ground the books do not know (a club gone from the save) takes nothing.
            if (!clubs.TryGetValue(match.HomeTeamId, out var home)
                || !leagueSize.TryGetValue((home.Country, home.Division), out var teams))
            {
                match.GateReceipts = 0m;
                continue;
            }

            var fill = Gate.Fill(
                form.GetValueOrDefault(home.Id),
                strength.GetValueOrDefault(home.Id),
                strength.GetValueOrDefault(match.AwayTeamId));
            var fullHouse = Gate.FullHouse(home.WeeklyIncome, teams, seasonWeeks) * Stadium.Capacity(home.Stands);
            var receipts = Gate.Receipts(fullHouse, fill, match.Competition.Kind);

            match.GateReceipts = receipts;
            home.Budget += receipts;
            home.Ledger.Gate += receipts;
        }
    }

    /// <summary>
    /// The sponsor's bonus for each league win, to a club on that deal. Read
    /// with the gates, so each match is paid once, a live one included.
    /// </summary>
    private static void PayWinBonuses(
        List<Match> unpaid, Dictionary<Guid, Team> clubs, Dictionary<(string, int), int> leagueSize)
    {
        foreach (var match in unpaid.Where(m => m.Competition.Kind == CompetitionKind.League && m.HomeGoals != m.AwayGoals))
        {
            var winnerId = match.HomeGoals > match.AwayGoals ? match.HomeTeamId : match.AwayTeamId;
            if (clubs.TryGetValue(winnerId, out var winner)
                && winner.SponsorDeal == SponsorDeal.PerWin
                && leagueSize.TryGetValue((winner.Country, winner.Division), out var teams))
                Sponsorship.Pay(winner, Sponsorship.WinBonus(winner, teams));
        }
    }

    /// <summary>
    /// A week of building: each stand under way comes a week nearer, and one
    /// that is finished opens. After the week's gates, so a stand opens for
    /// the next home match.
    /// </summary>
    public async Task BuildWeekAsync(Guid seasonId, CancellationToken ct)
    {
        var building = await db.Teams
            .Where(t => t.SeasonId == seasonId && t.StandWeeksLeft > 0)
            .ToListAsync(ct);

        foreach (var club in building)
            if (--club.StandWeeksLeft == 0)
                club.Stands++;
    }

    /// <summary>Points a league game so far, for every club that has played one.</summary>
    private async Task<Dictionary<Guid, double?>> LeagueFormAsync(Guid seasonId, CancellationToken ct)
    {
        var results = await db.Matches
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed && m.Competition.Kind == CompetitionKind.League)
            .Select(m => new { m.HomeTeamId, m.AwayTeamId, m.HomeGoals, m.AwayGoals })
            .ToListAsync(ct);

        var tally = new Dictionary<Guid, (int Points, int Played)>();
        void Add(Guid team, int points)
        {
            var (p, n) = tally.GetValueOrDefault(team);
            tally[team] = (p + points, n + 1);
        }

        foreach (var r in results)
        {
            Add(r.HomeTeamId, r.HomeGoals > r.AwayGoals ? 3 : r.HomeGoals == r.AwayGoals ? 1 : 0);
            Add(r.AwayTeamId, r.AwayGoals > r.HomeGoals ? 3 : r.HomeGoals == r.AwayGoals ? 1 : 0);
        }

        return tally.ToDictionary(t => t.Key, t => (double?)t.Value.Points / t.Value.Played);
    }
}
