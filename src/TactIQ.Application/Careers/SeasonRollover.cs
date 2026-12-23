using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.DomesticCups;
using TactIQ.Application.Europe;
using TactIQ.Application.Finances;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// Closing one season and opening the next.
///
/// A save used to end where the table did. Here the career goes on: what
/// happened is written down, every player is a year older, the ones whose
/// careers have ended are replaced from the academy, and the fixtures are
/// redrawn. What carries over is everything a manager built — his squad, his
/// money, his shape and his record.
/// </summary>
public class SeasonRollover(
    IAppDbContext db,
    IScheduleGenerator scheduleGenerator,
    IStandingsCalculator standings)
{
    /// <summary>What one year did to a career, for the manager to read.</summary>
    public record Summary(
        int Year,
        IReadOnlyList<SeasonRecord> Records,
        IReadOnlyList<RetiredPlayer> Retired,
        IReadOnlyList<DevelopedPlayer> Improved,
        IReadOnlyList<DevelopedPlayer> Declined,
        IReadOnlyList<ReleasedPlayer> Released,
        BoardVerdict? Board,
        IReadOnlyList<ReturnedPlayer>? Returned = null,
        IReadOnlyList<Promotion.Move>? Moves = null);

    /// <summary>A player of the manager's back from a loan, or one he borrowed going home.</summary>
    public record ReturnedPlayer(string Name, int Appearances, string OtherClub, bool BackToUs);

    /// <summary>What the board made of the manager's year, and what it asks of the next.</summary>
    public record BoardVerdict(
        BoardGoal Goal,
        int TargetRank,
        int? FinishedRank,
        bool Met,
        int Confidence,
        bool Dismissed,
        string ClubName,
        BoardGoal NextGoal,
        int NextTargetRank);

    /// <summary>A player of the manager's whose contract ran out, and where he went.</summary>
    public record ReleasedPlayer(string Name, int Age, int Overall, string? ToTeamName);

    public record RetiredPlayer(string Name, int Age, int Overall, string TeamName, string? ReplacedBy);

    public record DevelopedPlayer(string Name, int Age, int Before, int After, string TeamName);

    /// <summary>
    /// Rolls the save on a year. The season must be finished: a career cannot
    /// move on from a table that is still being played.
    /// </summary>
    public async Task<Summary> AdvanceAsync(Season season, Random random, CancellationToken ct)
    {
        var competitions = await db.Competitions
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == season.Id)
            .ToListAsync(ct);

        if (competitions.Count == 0 || !competitions.All(c => c.IsFinished))
            throw new InvalidOperationException("Mövsüm bitmədən növbəti mövsümə keçmək olmaz.");

        // The year's last gates, before anyone looks at the books.
        await new ClubAccounts(db).TakeGatesAsync(season.Id, ct);

        var clubs = await db.Teams
            .Include(t => t.Players)
            .Where(t => t.SeasonId == season.Id)
            .ToListAsync(ct);

        // The year's books close with its last gate; the summer's spending is
        // next year's, and a new year brings new sponsor offers.
        foreach (var club in clubs)
        {
            ClubBooks.Close(club);
            club.SponsorDeal = SponsorDeal.None;
        }

        // The year's matches are cleared below, so their records are kept now.
        await ClubRecordBook.CloseSeasonAsync(db, season, clubs, ct);
        await ManagerCareer.CloseYearAsync(db, season, clubs, ct);
        await PlayerHistory.CloseYearAsync(db, season, clubs, ct);

        var (records, tables) = await WriteHistoryAsync(season, competitions, clubs, ct);
        var finishingOrder = FinishingOrder(competitions, tables);
        var topFlightOrder = FinishingOrder(competitions.Where(c => c.Division == 1).ToList(), tables);

        // Read before the cups are cleared away with the rest of the season.
        // A reserve team may win its country's cup but never plays in Europe;
        // its place then goes down the table, as when there is no cup.
        var reserveTeams = clubs.Where(c => c.IsReserveTeam).Select(c => c.Id).ToHashSet();
        var cupWinners = competitions
            .Where(c => c is { Kind: CompetitionKind.DomesticCup, Country: not null, WinnerTeamId: not null })
            .Where(c => !reserveTeams.Contains(c.WinnerTeamId!.Value))
            .ToDictionary(c => c.Country!, c => c.WinnerTeamId!.Value);

        var judged = JudgeSeason(season, clubs, records, competitions);

        AdjustIncomes(clubs, tables.Values);
        BuildStands(season, clubs, tables.Values, SeasonCalendar.Length(competitions));

        // Home first: the owning club decides on his contract, and his year
        // away is what he develops from.
        var returned = ReturnLoans(season, clubs);
        var released = SettleContracts(season, clubs, random);
        var (retired, improved, declined) = AgeEveryone(clubs, season.CurrentWeek, random);

        // Up and down before the fixtures are drawn, so each club starts the
        // new year in the league it earned.
        var moves = Promotion.Apply(competitions, tables, clubs);

        await RedrawFixturesAsync(season, competitions, clubs, ct);
        SetExpectedFinishes(competitions, clubs, season.UserTeamId);
        var verdict = SetNextGoal(season, competitions, clubs, judged);
        OfferJobs(season, clubs, judged);

        // The academy's boys for the manager's club; last summer's he did not sign are gone.
        AcademyIntake.Write(season,
            season.SackedBy is null && clubs.FirstOrDefault(c => c.Id == season.UserTeamId) is { } academyClub
                ? AcademyIntake.Draw(academyClub, random)
                : []);

        // Europe next year goes by this year's tables and cups, drawn with the
        // squads as they stand after the summer; the cups are seeded by the
        // tables too.
        // Europe looks at the top flights alone; a second-division club gets
        // there only by winning its country's cup.
        db.Competitions.AddRange(EuropeService.CreateCompetitions(
            season.Id, topFlightOrder, EuropeService.Describe(clubs), random, cupWinners));

        db.Competitions.AddRange(DomesticCupService.CreateAll(
            season.Id,
            finishingOrder,
            DomesticCupService.SeasonLength(competitions),
            random));

        season.Year++;
        season.CurrentWeek = 0;
        BudgetHistory.Clear(season);

        await db.SaveChangesAsync(ct);

        return new Summary(season.Year - 1, records, retired, improved, declined, released, verdict, returned, moves);
    }

    /// <summary>Sends every loaned player back to the club that owns him.</summary>
    private static List<ReturnedPlayer> ReturnLoans(Season season, List<Team> clubs)
    {
        var byId = clubs.ToDictionary(c => c.Id);
        var returned = new List<ReturnedPlayer>();

        foreach (var host in clubs)
        {
            foreach (var player in host.Players.Where(p => p.IsOnLoan).ToList())
            {
                if (!byId.TryGetValue(player.LoanedFromTeamId!.Value, out var owner))
                {
                    player.LoanedFromTeamId = null;
                    continue;
                }

                Loans.Return(player, host, owner);

                if (owner.Id == season.UserTeamId)
                    returned.Add(new ReturnedPlayer(player.Name, player.SeasonAppearances, host.Name, BackToUs: true));
                else if (host.Id == season.UserTeamId)
                    returned.Add(new ReturnedPlayer(player.Name, player.SeasonAppearances, owner.Name, BackToUs: false));
            }
        }

        // A count that drifted from the squads (a player retired abroad, say)
        // must not leave a club short of room for good.
        foreach (var club in clubs)
            club.PlayersOnLoan = 0;

        return returned;
    }

    /// <summary>
    /// The board's view of the year: whether the goal was met, and whether the
    /// manager keeps his job. Only a Manager Mode save has a board.
    /// </summary>
    private static BoardVerdict? JudgeSeason(
        Season season, List<Team> clubs, List<SeasonRecord> records, List<Competition> competitions)
    {
        if (season.GameMode != GameMode.ManagerMode || season.UserTeamId is not { } teamId
            || season.BoardTargetRank <= 0)
            return null;

        var club = clubs.FirstOrDefault(c => c.Id == teamId);
        if (club is null)
            return null;

        var finished = records.FirstOrDefault(r => r.UserRank is not null)?.UserRank;

        // A club asked to go up that went up through the play-off has done
        // what it was asked, wherever it finished.
        var wonPlayoff = season.BoardGoal == BoardGoal.Promotion
                         && competitions.Any(c => c.Kind == CompetitionKind.PromotionPlayoff && c.WinnerTeamId == teamId);
        var judgedRank = wonPlayoff ? season.BoardTargetRank : finished;
        var met = judgedRank is { } rank && rank <= season.BoardTargetRank;

        season.BoardConfidence = Careers.Board.Clamp(season.BoardConfidence
            + (judgedRank is { } r ? Careers.Board.SeasonEndChange(r, season.BoardTargetRank) : 0));

        var dismissed = Careers.Board.Dismisses(season.BoardConfidence, seasonEnd: true);
        var verdict = new BoardVerdict(
            season.BoardGoal, season.BoardTargetRank, finished, met, season.BoardConfidence,
            dismissed, club.Name, BoardGoal.None, 0);

        // The world reads the same year: the goal, and every trophy the club won.
        if (season.ManagerReputation == 0)
            season.ManagerReputation = JobMarket.Initial(club.TeamOverall);
        season.ManagerReputation = JobMarket.AfterSeason(
            season.ManagerReputation, met,
            competitions.Where(c => c.WinnerTeamId == teamId).Select(c => c.Kind));

        if (dismissed)
        {
            Careers.Board.Dismiss(season, club);
            season.ManagerReputation = JobMarket.Clamp(season.ManagerReputation + JobMarket.Dismissal);
        }

        return verdict;
    }

    /// <summary>
    /// The summer's offers, read from the squads as they stand after it: a
    /// dismissed manager hears from the clubs within his reach, one who met
    /// his goal from stronger clubs than his own, and anyone else from nobody.
    /// A manager dismissed during the year who has not yet taken a job hears
    /// afresh, so a save never ends the summer with no club and no way to one.
    /// </summary>
    private static void OfferJobs(Season season, List<Team> clubs, BoardVerdict? judged)
    {
        season.JobOffers = [];
        if (season.GameMode != GameMode.ManagerMode)
            return;

        var market = clubs
            .Where(c => !c.IsReserveTeam && c.Players.Any(p => p.IsStarter))
            .Select(c => (c.Id, c.TeamOverall))
            .ToList();

        if (judged is null)
        {
            if (season.UserTeamId is null && season.SackedBy is { } sackedBy)
            {
                var formerClub = clubs.Where(c => c.Name == sackedBy).Select(c => c.Id).ToList();
                season.JobOffers = [.. JobMarket.Offers(season.ManagerReputation, market, formerClub)];
            }
            return;
        }

        if (judged.Dismissed)
        {
            var former = clubs.Where(c => c.Name == judged.ClubName).Select(c => c.Id).ToList();
            season.JobOffers = [.. JobMarket.Offers(season.ManagerReputation, market, former)];
        }
        else if (judged.Met && season.UserTeamId is { } teamId && clubs.FirstOrDefault(c => c.Id == teamId) is { } current)
        {
            season.JobOffers = [.. JobMarket.Offers(season.ManagerReputation, market, [teamId], above: current.TeamOverall)];
        }
    }

    /// <summary>The goal for the year beginning, set once the squads and expectations are known.</summary>
    private static BoardVerdict? SetNextGoal(
        Season season, List<Competition> competitions, List<Team> clubs, BoardVerdict? judged)
    {
        if (season.GameMode != GameMode.ManagerMode || season.UserTeamId is not { } teamId)
            return judged;

        var club = clubs.FirstOrDefault(c => c.Id == teamId);
        var league = competitions.FirstOrDefault(c =>
            c.Kind == CompetitionKind.League && c.Entries.Any(e => e.TeamId == teamId));
        if (club is null || league is null)
            return judged;

        Careers.Board.SetGoal(season, club, league.TeamCount);

        return judged is null
            ? null
            : judged with { NextGoal = season.BoardGoal, NextTargetRank = season.BoardTargetRank };
    }

    /// <summary>
    /// Each club's income for next season follows how it finished against
    /// what its eleven was expected to do.
    /// </summary>
    private static void AdjustIncomes(List<Team> clubs, IEnumerable<IReadOnlyList<Guid>> tables)
    {
        var byId = clubs.ToDictionary(c => c.Id);

        foreach (var table in tables)
        {
            for (var i = 0; i < table.Count; i++)
            {
                if (byId.TryGetValue(table[i], out var club))
                    club.WeeklyIncome = Wages.IncomeAfter(club.WeeklyIncome, club.ExpectedFinish, i + 1, table.Count);
            }
        }
    }

    /// <summary>
    /// Computer clubs that finished high and have money to spare build a
    /// stand over the summer, as the manager may; it opens in the new season.
    /// </summary>
    private static void BuildStands(
        Season season, List<Team> clubs, IEnumerable<IReadOnlyList<Guid>> tables, int seasonWeeks)
    {
        var byId = clubs.ToDictionary(c => c.Id);

        foreach (var table in tables)
            for (var i = 0; i < table.Count; i++)
                if (table[i] != season.UserTeamId
                    && byId.TryGetValue(table[i], out var club)
                    && Stadium.AiBuilds(club, i + 1, table.Count, seasonWeeks))
                    Stadium.Start(club, seasonWeeks);
    }

    /// <summary>What each club's eleven is expected to do in the year beginning.</summary>
    private static void SetExpectedFinishes(List<Competition> competitions, List<Team> clubs, Guid? userTeamId)
    {
        var byId = clubs.ToDictionary(c => c.Id);

        foreach (var league in competitions.Where(c => c.Kind == CompetitionKind.League))
        {
            var entrants = league.Entries
                .Select(e => byId.GetValueOrDefault(e.TeamId))
                .OfType<Team>()
                .ToList();

            foreach (var (id, rank) in Wages.ExpectedFinishes(entrants))
            {
                byId[id].ExpectedFinish = rank;
                // The manager keeps the staff he chose; the computer sets its own.
                if (id != userTeamId)
                    ClubStaff.SetForComputer(byId[id], rank, entrants.Count);
            }
        }
    }

    /// <summary>
    /// A year comes off every contract. A computer club renews the players it
    /// wants and those it cannot spare; the rest, and any of the manager's he
    /// did not renew, leave for nothing — to the computer club that needs them
    /// most, or out of the game. A gap the manager's departures leave below a
    /// line's floor is filled from the academy.
    /// </summary>
    private List<ReleasedPlayer> SettleContracts(Season season, List<Team> clubs, Random random)
    {
        foreach (var player in clubs.SelectMany(c => c.Players))
            player.ContractYears--;

        var released = new List<ReleasedPlayer>();

        foreach (var club in clubs)
        {
            var managed = club.Id == season.UserTeamId;

            foreach (var player in club.Players.Where(p => p.ContractYears <= 0).ToList())
            {
                if (!managed && (Contracts.AiKeeps(player) || !SquadLimits.CanSell(club, player)))
                {
                    Contracts.Sign(player, club.LeagueKey);
                    continue;
                }

                if (managed && !SquadLimits.CanSell(club, player))
                {
                    var youth = YouthAcademy.Promote(club, player, random);
                    Join(club, youth);
                }

                club.Players.Remove(player);
                player.LeaveLineup();

                var to = ContractExpiry.Destination(player, club, clubs, season.UserTeamId);
                if (to is null)
                {
                    db.Players.Remove(player);
                }
                else
                {
                    to.Players.Add(player);
                    player.TeamId = to.Id;
                    Contracts.Sign(player, to.LeagueKey);

                    db.Transfers.Add(new Transfer
                    {
                        Id = Guid.NewGuid(),
                        SeasonId = season.Id,
                        PlayerId = player.Id,
                        PlayerName = player.Name,
                        FromTeamId = club.Id,
                        FromTeamName = club.Name,
                        ToTeamId = to.Id,
                        ToTeamName = to.Name,
                        Amount = 0m,
                        Week = 0,
                        Year = season.Year + 1,
                        Window = TransferWindow.Summer,
                        CompletedAt = DateTime.UtcNow
                    });
                }

                if (managed)
                    released.Add(new ReleasedPlayer(player.Name, player.Age, player.Overall, to?.Name));
            }
        }

        return released;
    }

    /// <summary>
    /// Writes down how each league finished before the table is cleared, which
    /// is the only moment the information still exists.
    /// </summary>
    /// <summary>
    /// Each country's clubs in the order the year left them: the top flight's
    /// table, then the tier below. A cup seeds from all of it; Europe is given
    /// the top flights' alone.
    /// </summary>
    private static Dictionary<string, IReadOnlyList<Guid>> FinishingOrder(
        List<Competition> competitions, Dictionary<Guid, IReadOnlyList<Guid>> tables) =>
        competitions
            .Where(c => c.Kind == CompetitionKind.League && c.Country is not null && tables.ContainsKey(c.Id))
            .GroupBy(c => c.Country!)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Guid>)g.OrderBy(c => c.Division).SelectMany(c => tables[c.Id]).ToList());

    private async Task<(List<SeasonRecord> Records, Dictionary<Guid, IReadOnlyList<Guid>> Tables)> WriteHistoryAsync(
        Season season,
        List<Competition> competitions,
        List<Team> clubs,
        CancellationToken ct)
    {
        var records = new List<SeasonRecord>();
        var tables = new Dictionary<Guid, IReadOnlyList<Guid>>();
        var byId = clubs.ToDictionary(c => c.Id);

        foreach (var competition in competitions.Where(c => c.Kind == CompetitionKind.League))
        {
            var entrants = competition.Entries
                .Select(e => byId.GetValueOrDefault(e.TeamId))
                .Where(t => t is not null)
                .Select(t => t!)
                .ToList();

            // Read only: these same rows are deleted a moment later when the
            // fixtures are redrawn, and tracking them twice would leave the
            // save trying to update records it has already removed.
            var matches = await db.Matches
                .AsNoTracking()
                .Where(m => m.CompetitionId == competition.Id && m.IsPlayed)
                .ToListAsync(ct);

            var table = standings.Calculate(entrants, matches);
            var champion = table.FirstOrDefault();
            var scorer = await TopScorerAsync(matches.Select(m => m.Id).ToList(), clubs, ct);
            var awards = SeasonAwards.Pick(matches, clubs, competition.TotalWeeks);

            tables[competition.Id] = table.Select(row => row.TeamId).ToList();
            var user = season.UserTeamId is { } mine
                ? table.FirstOrDefault(row => row.TeamId == mine)
                : null;

            var record = new SeasonRecord
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                Year = season.Year,
                CompetitionName = competition.Name,
                Country = competition.Country,
                ChampionTeamId = champion?.TeamId,
                ChampionTeamName = champion?.TeamName,
                UserRank = user?.Rank,
                UserPoints = user?.Points,
                UserBudget = season.UserTeamId is { } id && byId.TryGetValue(id, out var club)
                    ? club.Budget
                    : null,
                RecordedAt = DateTime.UtcNow,
                TopScorerName = scorer?.Name,
                TopScorerTeamName = scorer?.TeamName,
                TopScorerGoals = scorer?.Goals,
                PlayerOfSeasonName = awards.Best?.Name,
                PlayerOfSeasonTeamName = awards.Best?.TeamName,
                PlayerOfSeasonRating = awards.Best?.Rating,
                YoungPlayerName = awards.Young?.Name,
                YoungPlayerTeamName = awards.Young?.TeamName,
                YoungPlayerRating = awards.Young?.Rating,
                TeamOfSeasonJson = TeamOfSeason.Write(awards.Eleven)
            };

            db.SeasonRecords.Add(record);
            records.Add(record);
        }

        // The cups are written down too, for the history and the trophy
        // cabinet; they are kept out of the list the board judges by.
        foreach (var cup in competitions.Where(c => c.Kind != CompetitionKind.League && c.WinnerTeamId is not null))
        {
            var cupMatches = await db.Matches
                .AsNoTracking()
                .Where(m => m.CompetitionId == cup.Id && m.IsPlayed)
                .Select(m => m.Id)
                .ToListAsync(ct);

            var scorer = await TopScorerAsync(cupMatches, clubs, ct);

            db.SeasonRecords.Add(new SeasonRecord
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                Year = season.Year,
                CompetitionName = cup.Name,
                Country = cup.Country,
                Kind = cup.Kind,
                ChampionTeamId = cup.WinnerTeamId,
                ChampionTeamName = byId.GetValueOrDefault(cup.WinnerTeamId!.Value)?.Name,
                RecordedAt = DateTime.UtcNow,
                TopScorerName = scorer?.Name,
                TopScorerTeamName = scorer?.TeamName,
                TopScorerGoals = scorer?.Goals
            });
        }

        return (records, tables);
    }

    private sealed record Scorer(string Name, string TeamName, int Goals);

    /// <summary>
    /// Who scored most in these matches. Own goals do not count; level on goals,
    /// the one with more assists, then the name.
    /// </summary>
    private async Task<Scorer?> TopScorerAsync(List<Guid> matchIds, List<Team> clubs, CancellationToken ct)
    {
        if (matchIds.Count == 0)
            return null;

        var events = await db.MatchEvents
            .AsNoTracking()
            .Where(e => matchIds.Contains(e.MatchId) && e.EventType == MatchEventType.Goal)
            .Select(e => new { e.PlayerId, e.AssistPlayerId })
            .ToListAsync(ct);

        var goals = events.Where(e => e.PlayerId is not null)
            .GroupBy(e => e.PlayerId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        if (goals.Count == 0)
            return null;

        var assists = events.Where(e => e.AssistPlayerId is not null)
            .GroupBy(e => e.AssistPlayerId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var where = clubs
            .SelectMany(c => c.Players.Select(p => (Player: p, Club: c)))
            .ToDictionary(x => x.Player.Id);

        return goals
            .Where(g => where.ContainsKey(g.Key))
            .Select(g => (Who: where[g.Key], Goals: g.Value, Assists: assists.GetValueOrDefault(g.Key)))
            .OrderByDescending(x => x.Goals)
            .ThenByDescending(x => x.Assists)
            .ThenBy(x => x.Who.Player.Name, StringComparer.Ordinal)
            .Select(x => new Scorer(x.Who.Player.Name, x.Who.Club.Name, x.Goals))
            .FirstOrDefault();
    }

    /// <summary>
    /// Ages every player in the save, retires the ones whose careers have run
    /// out, and brings a youth player through for each of them so no squad is
    /// left short.
    /// </summary>
    private (List<RetiredPlayer>, List<DevelopedPlayer>, List<DevelopedPlayer>) AgeEveryone(
        List<Team> clubs, int weeksPlayed, Random random)
    {
        var retired = new List<RetiredPlayer>();
        var improved = new List<DevelopedPlayer>();
        var declined = new List<DevelopedPlayer>();
        var leaving = new HashSet<Guid>();

        foreach (var club in clubs)
        {
            // The year's training is read once, then the count starts again.
            var regime = Training.Regime(club.HeavyTrainingWeeks, club.LightTrainingWeeks, weeksPlayed);
            club.HeavyTrainingWeeks = 0;
            club.LightTrainingWeeks = 0;

            // Copied, because the squad is rebuilt as it is walked.
            foreach (var player in club.Players.ToList())
            {
                var change = PlayerDevelopment.Advance(player, random, regime, club.YouthStaff);
                player.LastSeasonOverall = change.Before;
                (player.Form, player.Morale) = PlayerSpirit.NewSeason(player.Morale);
                Promises.NewSeason(player);

                // The summer rests everyone: legs recover, the bookings are
                // wiped and most injuries heal; a long one carries what is left
                // of it into the new season. A ban stands, as it does in real
                // football, and is served next season.
                player.Condition = 100;
                player.YellowCards = 0;
                player.SeasonAppearances = 0;
                player.MatchesInjured = Math.Max(0, player.MatchesInjured - InjuryRules.SummerWeeks);
                if (player.MatchesInjured == 0)
                    player.Injury = InjuryKind.None;

                if (change.Retired)
                {
                    var replacement = YouthAcademy.Promote(club, player, random);

                    retired.Add(new RetiredPlayer(
                        player.Name, player.Age, change.Before, club.Name, replacement.Name));

                    club.Players.Remove(player);
                    db.Players.Remove(player);

                    // Added through the set, not the squad list alone: the id is
                    // assigned up front, so EF would otherwise take the youth
                    // player for an existing row and try to update nothing.
                    Join(club, replacement);

                    // Nothing may touch him again: a row cannot be both updated
                    // and deleted in the same save.
                    leaving.Add(player.Id);

                    continue;
                }

                var moved = new DevelopedPlayer(
                    player.Name, player.Age, change.Before, change.After, club.Name);

                if (change.Improved) improved.Add(moved);
                else if (change.Declined) declined.Add(moved);
            }

            // A side may be left with fewer than eleven when careers end, so
            // the strongest available fill the gaps. The manager can change it;
            // what matters is that a club always has an eleven to field.
            RestoreElevenIfShort(club, leaving);
        }

        return (retired, improved, declined);
    }

    /// <summary>
    /// Adds a new player to the save and to his club's squad. Adding him to the
    /// set already puts him in the squad when the club is tracked, so he is
    /// added to the list only if he is not there yet: twice over, a squad
    /// counts one youngster as two and lets more players go than it has.
    /// </summary>
    private void Join(Team club, Player player)
    {
        db.Players.Add(player);
        if (!club.Players.Contains(player))
            club.Players.Add(player);
    }

    /// <summary>
    /// Makes sure a club still has eleven starters after a year of retirements,
    /// filling any gap with the best player available in that line.
    /// </summary>
    private static void RestoreElevenIfShort(Team club, HashSet<Guid> leaving)
    {
        // Players on their way out of the game are not part of any side.
        var available = club.Players.Where(p => !leaving.Contains(p.Id)).ToList();

        if (available.Count(p => p.IsStarter) == Seeding.SquadRules.StarterCount)
            return;

        // Rebuild from the shape the club plays, which is what the squad screen
        // and the match engine both read.
        var shape = Simulation.FormationShape.IsKnown(club.Formation)
            ? Simulation.FormationShape.Of(club.Formation)
            : Simulation.FormationShape.Of("4-4-2");

        foreach (var player in available)
            player.LeaveLineup();

        var taken = new HashSet<Guid>();
        var slot = 1;

        foreach (var role in shape)
        {
            var line = Simulation.RoleFitness.LineOf(role);

            var best = available
                .Where(p => !taken.Contains(p.Id))
                .OrderByDescending(p => p.Position == line)
                .ThenByDescending(p => Simulation.RoleFitness.For(p.Role, role))
                .ThenByDescending(p => p.Overall)
                .FirstOrDefault();

            if (best is null)
                break;

            taken.Add(best.Id);
            best.IsStarter = true;
            best.LineupSlot = slot++;
        }
    }

    /// <summary>
    /// Clears last year's results and draws a new calendar. The clubs are the
    /// same, so the league they play in is the same; only the fixtures and the
    /// table start again.
    /// </summary>
    private async Task RedrawFixturesAsync(
        Season season, List<Competition> competitions, List<Team> clubs, CancellationToken ct)
    {
        var oldMatches = await db.Matches
            .Where(m => m.Competition.SeasonId == season.Id)
            .ToListAsync(ct);

        db.Matches.RemoveRange(oldMatches);

        // The leagues' weeks: the play-off weeks after them stay free.
        var seasonLength = SeasonCalendar.LeagueWeeks(competitions);

        foreach (var competition in competitions)
        {
            if (competition.Kind != CompetitionKind.League)
            {
                // Last year's European competitions and any old-format cup
                // are cleared away; next year's are drawn after the redraw.
                // Their entries go with them through the cascade rather than
                // being removed separately, which would delete the same rows
                // twice.
                db.Competitions.Remove(competition);
                continue;
            }

            competition.CurrentWeek = 1;
            competition.WinnerTeamId = null;
            competition.PrizesPaid = false;

            var teamIds = competition.Entries.Select(e => e.TeamId).ToList();

            var fixtures = scheduleGenerator
                .Generate(teamIds)
                .Select(f => new Match
                {
                    CompetitionId = competition.Id,
                    WeekNumber = f.WeekNumber,
                    HomeTeamId = f.HomeTeamId,
                    AwayTeamId = f.AwayTeamId
                })
                .ToList();

            // Every league finishes in the season's last week.
            LeagueCalendar.Spread(fixtures, competition.TotalWeeks, seasonLength);
            db.Matches.AddRange(fixtures);
        }

        // Last year's business is history; this year's market starts clean.
        var offers = await db.TransferOffers
            .Where(o => o.SeasonId == season.Id && o.Status == OfferStatus.Pending)
            .ToListAsync(ct);

        foreach (var offer in offers)
        {
            offer.Status = OfferStatus.Expired;
            offer.ResponseReason = "Mövsüm bitdi.";
        }
    }
}
