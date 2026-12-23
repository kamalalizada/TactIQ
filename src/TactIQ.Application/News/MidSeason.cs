using System.Globalization;
using TactIQ.Application.Careers;
using TactIQ.Application.Standings;

namespace TactIQ.Application.News;

/// <summary>
/// The club's first half in one item, written the week its league plays the
/// round that halves the season (19 of 38, 23 of 46): where it stands, its
/// record, its best man and top scorer so far, and how it sits with the
/// board's goal.
/// </summary>
public static class MidSeason
{
    /// <summary>The round after which half the league's rounds are played.</summary>
    public static int HalfRound(int rounds) => rounds / 2;

    public static (string Headline, string Body) Write(
        string league, StandingsRow row, StandingsRow leader, int clubs, int targetRank,
        YearStarDto? player, YearStarDto? scorer)
    {
        var parts = new List<string>
        {
            $"{league}: {clubs} klub arasında {row.Rank}. yer, {row.Points} xal. " +
            $"{row.Won} qələbə, {row.Drawn} heç-heçə, {row.Lost} məğlubiyyət; qollar {row.GoalsFor}–{row.GoalsAgainst}."
        };

        parts.Add(row.TeamId == leader.TeamId
            ? "Cədvəlin başındasınız."
            : $"Lider {leader.TeamName}, {leader.Points} xal: {leader.Points - row.Points} xal öndədir.");

        if (scorer is not null)
            parts.Add($"Bombardir: {scorer.Name}, {scorer.Goals} qol.");
        if (player is { AverageRating: { } rating })
            parts.Add($"Ən yaxşı oyunçu: {player.Name}, {player.Appearances} matçda orta reytinq " +
                      $"{rating.ToString("0.00", CultureInfo.InvariantCulture)}.");

        if (targetRank > 0)
            parts.Add(row.Rank <= targetRank
                ? $"İdarə heyətinin hədəfi {targetRank}. yer: yoldasınız."
                : $"İdarə heyətinin hədəfi {targetRank}. yer: {row.Rank - targetRank} pillə geridəsiniz.");

        return ($"Mövsümün yarısı: {row.TeamName} {row.Rank}. yerdə", string.Join(" ", parts));
    }
}
