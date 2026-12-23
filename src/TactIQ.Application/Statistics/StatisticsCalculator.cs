using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Statistics;

public class StatisticsCalculator : IStatisticsCalculator
{
    public LeagueStatisticsDto Calculate(
        IReadOnlyList<Team> teams,
        IReadOnlyList<Match> matches,
        int formLength = 5,
        int chartSize = 10)
    {
        var played = matches.Where(m => m.IsPlayed).ToList();
        var tallies = BuildTallies(teams, played);

        var scorers = Rank(tallies, t => t.Goals, chartSize);
        var assists = Rank(tallies, t => t.Assists, chartSize);
        var booked = Rank(tallies, t => t.YellowCards * 2 + t.RedCards * 5, chartSize);
        var rated = TopRated(tallies, chartSize);

        var totalGoals = played.Sum(m => m.HomeGoals + m.AwayGoals);
        var cleanSheets = played.Count(m => m.HomeGoals == 0) + played.Count(m => m.AwayGoals == 0);

        return new LeagueStatisticsDto(
            scorers,
            assists,
            booked,
            BuildForm(teams, played, formLength),
            played.Count,
            totalGoals,
            played.Count == 0 ? 0 : Math.Round(totalGoals / (double)played.Count, 2),
            cleanSheets,
            DescribeBiggestWin(played),
            rated,
            BuildTeamXg(teams, played));
    }

    /// <summary>
    /// Best average match rating among those who have played enough: at least
    /// three matches and two in five of the most anyone has been rated in.
    /// </summary>
    private static IReadOnlyList<PlayerStatRow> TopRated(List<Tally> tallies, int size)
    {
        var most = tallies.Select(t => t.Rated).DefaultIfEmpty(0).Max();
        var enough = Math.Max(3, (int)Math.Ceiling(most * 0.4));

        return tallies
            .Where(t => t.Rated >= enough)
            .OrderByDescending(t => t.RatingSum / t.Rated)
            .ThenByDescending(t => t.Rated)
            .Take(size)
            .Select((t, i) => new PlayerStatRow(
                i + 1, t.Player.Id, t.Player.Name, t.Player.Position, t.Team.Id, t.Team.Name,
                t.Goals, t.Assists, t.YellowCards, t.RedCards, t.MatchesPlayed,
                Math.Round(t.RatingSum / t.Rated, 2)))
            .ToList();
    }

    /// <summary>Expected goals for and against each club, from the matches that kept them.</summary>
    private static IReadOnlyList<TeamXgRow> BuildTeamXg(IReadOnlyList<Team> teams, List<Match> played)
    {
        var rows = teams.ToDictionary(t => t.Id, t => new TeamXgRow(t.Id, t.Name, 0, 0, 0, 0, 0));

        foreach (var match in played)
        {
            if (MatchStatisticsStore.Read(match.StatisticsJson) is not { } s)
                continue;

            Add(match.HomeTeamId, s.Home.Xg, s.Away.Xg, match.HomeGoals, match.AwayGoals);
            Add(match.AwayTeamId, s.Away.Xg, s.Home.Xg, match.AwayGoals, match.HomeGoals);
        }

        return rows.Values
            .Where(r => r.Matches > 0)
            .Select(r => r with { Xg = Math.Round(r.Xg, 1), XgAgainst = Math.Round(r.XgAgainst, 1) })
            .OrderByDescending(r => r.Xg - r.XgAgainst)
            .ToList();

        void Add(Guid team, double xg, double against, int goals, int conceded)
        {
            if (!rows.TryGetValue(team, out var r))
                return;
            rows[team] = r with
            {
                Matches = r.Matches + 1,
                Xg = r.Xg + xg,
                XgAgainst = r.XgAgainst + against,
                Goals = r.Goals + goals,
                GoalsAgainst = r.GoalsAgainst + conceded
            };
        }
    }

    public HeadToHeadSummary HeadToHead(Team teamA, Team teamB, IReadOnlyList<Match> matches)
    {
        var meetings = matches
            .Where(m => m.IsPlayed)
            .Where(m => (m.HomeTeamId == teamA.Id && m.AwayTeamId == teamB.Id)
                     || (m.HomeTeamId == teamB.Id && m.AwayTeamId == teamA.Id))
            .OrderBy(m => m.WeekNumber)
            .ToList();

        int aWins = 0, bWins = 0, draws = 0, aGoals = 0, bGoals = 0;

        foreach (var m in meetings)
        {
            var (forA, forB) = m.HomeTeamId == teamA.Id
                ? (m.HomeGoals, m.AwayGoals)
                : (m.AwayGoals, m.HomeGoals);

            aGoals += forA;
            bGoals += forB;

            if (forA > forB) aWins++;
            else if (forB > forA) bWins++;
            else draws++;
        }

        return new HeadToHeadSummary(
            teamA.Id, teamA.Name,
            teamB.Id, teamB.Name,
            aWins, draws, bWins,
            aGoals, bGoals,
            meetings.Select(m => new HeadToHeadMatch(
                m.Id,
                m.WeekNumber,
                m.HomeTeam?.Name ?? string.Empty,
                m.HomeGoals,
                m.AwayGoals,
                m.AwayTeam?.Name ?? string.Empty)).ToList());
    }

    private static List<Tally> BuildTallies(IReadOnlyList<Team> teams, List<Match> played)
    {
        var byPlayer = teams
            .SelectMany(t => t.Players.Select(p => (Player: p, Team: t)))
            .ToDictionary(x => x.Player.Id, x => new Tally(x.Player, x.Team));

        foreach (var match in played)
        {
            // The engine records events, not line-ups, so a player counts as having
            // appeared in a match only once he does something in it.
            var appeared = new HashSet<Guid>();

            foreach (var e in match.Events)
            {
                if (e.PlayerId is { } playerId && byPlayer.TryGetValue(playerId, out var tally))
                {
                    appeared.Add(playerId);

                    switch (e.EventType)
                    {
                        case MatchEventType.Goal: tally.Goals++; break;
                        case MatchEventType.YellowCard: tally.YellowCards++; break;
                        case MatchEventType.RedCard: tally.RedCards++; break;
                    }
                }

                if (e.AssistPlayerId is { } assistId && byPlayer.TryGetValue(assistId, out var assister))
                {
                    appeared.Add(assistId);
                    assister.Assists++;
                }
            }

            // A match that kept its statistics knows who was on the pitch and
            // how each one rated; an older one only knows who did something.
            if (MatchStatisticsStore.Read(match.StatisticsJson) is { } stats)
            {
                appeared = stats.Players
                    .Where(l => l.Minutes > 0 && byPlayer.ContainsKey(l.PlayerId))
                    .Select(l => l.PlayerId)
                    .ToHashSet();

                foreach (var line in stats.Players.Where(l => l.Rating is not null && byPlayer.ContainsKey(l.PlayerId)))
                {
                    byPlayer[line.PlayerId].RatingSum += line.Rating!.Value;
                    byPlayer[line.PlayerId].Rated++;
                }
            }

            foreach (var playerId in appeared)
                byPlayer[playerId].MatchesPlayed++;
        }

        return byPlayer.Values.ToList();
    }

    private static IReadOnlyList<PlayerStatRow> Rank(
        List<Tally> tallies,
        Func<Tally, int> score,
        int size) =>
        tallies
            .Where(t => score(t) > 0)
            .OrderByDescending(score)
            .ThenByDescending(t => t.Goals)
            .ThenBy(t => t.Player.Name, StringComparer.OrdinalIgnoreCase)
            .Take(size)
            .Select((t, i) => new PlayerStatRow(
                i + 1,
                t.Player.Id,
                t.Player.Name,
                t.Player.Position,
                t.Team.Id,
                t.Team.Name,
                t.Goals,
                t.Assists,
                t.YellowCards,
                t.RedCards,
                t.MatchesPlayed))
            .ToList();

    private static IReadOnlyList<TeamFormRow> BuildForm(
        IReadOnlyList<Team> teams,
        List<Match> played,
        int formLength) =>
        teams.Select(team =>
        {
            var recent = played
                .Where(m => m.HomeTeamId == team.Id || m.AwayTeamId == team.Id)
                .OrderByDescending(m => m.WeekNumber)
                .ThenByDescending(m => m.Day)
                .Take(formLength)
                .ToList();

            var form = new List<string>();
            int scored = 0, conceded = 0, points = 0;

            foreach (var m in recent)
            {
                var (forTeam, against) = m.HomeTeamId == team.Id
                    ? (m.HomeGoals, m.AwayGoals)
                    : (m.AwayGoals, m.HomeGoals);

                scored += forTeam;
                conceded += against;

                if (forTeam > against) { form.Add("W"); points += 3; }
                else if (forTeam == against) { form.Add("D"); points += 1; }
                else form.Add("L");
            }

            return new TeamFormRow(team.Id, team.Name, form, scored, conceded, points);
        })
        // A cup's entrants include clubs with a bye; a club with no result has no form.
        .Where(f => f.Form.Count > 0)
        .OrderByDescending(f => f.PointsFromForm)
        .ThenByDescending(f => f.GoalsFor - f.GoalsAgainst)
        .ToList();

    private static string? DescribeBiggestWin(List<Match> played)
    {
        var biggest = played
            .Where(m => m.HomeGoals != m.AwayGoals)
            .OrderByDescending(m => Math.Abs(m.HomeGoals - m.AwayGoals))
            .ThenByDescending(m => m.HomeGoals + m.AwayGoals)
            .FirstOrDefault();

        return biggest is null
            ? null
            : $"{biggest.HomeTeam?.Name} {biggest.HomeGoals}-{biggest.AwayGoals} {biggest.AwayTeam?.Name}";
    }

    private sealed class Tally(Player player, Team team)
    {
        public Player Player { get; } = player;
        public Team Team { get; } = team;
        public int Goals { get; set; }
        public int Assists { get; set; }
        public int YellowCards { get; set; }
        public int RedCards { get; set; }
        public int MatchesPlayed { get; set; }
        public double RatingSum { get; set; }
        public int Rated { get; set; }
    }
}
