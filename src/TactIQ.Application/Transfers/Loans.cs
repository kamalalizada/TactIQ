using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

/// <summary>
/// A season's loan: a young player a club cannot give minutes to goes where he
/// will play, and comes back older and, if he played, better.
///
/// There is no fee and the club he plays for pays his wage. A loan runs to the
/// end of the season and cannot be cut short; the rollover sends everyone home
/// before contracts and development are settled.
/// </summary>
public static class Loans
{
    /// <summary>Past this age a player is no longer one a club lends out to grow.</summary>
    public const int MaxAge = 23;

    /// <summary>The computer lends only its youngest reserves.</summary>
    public const int AiMaxAge = 21;

    /// <summary>Below this a reserve is not one any club would start.</summary>
    public const int AiMinOverall = 60;

    /// <summary>Odds a computer club lends one of its youngsters in a summer.</summary>
    public const double AiChance = 0.35;

    /// <summary>
    /// Why the owning club will not lend him, or null if it will. A club lends
    /// a reserve; a player in its eleven is one it means to use.
    /// </summary>
    public static string? WhyOwnerRefuses(Player player, Team owner)
    {
        if (player.IsOnLoan)
            return "Bu oyunçu artıq icarədədir.";

        if (player.Age > MaxAge)
            return $"İcarəyə yalnız {MaxAge} yaşa qədər oyunçular verilir.";

        if (!AiTransferPolicy.IsReserve(player, owner))
            return $"{owner.Name} onu əsas heyətdə görür və icarəyə vermir.";

        return SquadLimits.WhyCannotSell(owner, player);
    }

    /// <summary>
    /// Whether he would walk into this club's eleven: he is no worse than the
    /// weakest starter it has in his line.
    /// </summary>
    public static bool WouldStart(Player player, Team club)
    {
        var line = club.Players
            .Where(p => p.IsStarter && p.Position == player.Position)
            .Select(p => p.Overall)
            .ToList();

        return line.Count > 0 && player.Overall >= line.Min();
    }

    /// <summary>
    /// The strongest computer club he would start for, or null if there is
    /// none: he is lent to play, and to play as high as he can. A club lends
    /// to a smaller side, never to one stronger than itself.
    /// </summary>
    public static Team? Host(Player player, Team owner, IEnumerable<Team> clubs, Guid? userTeamId)
    {
        var ownStrength = AiTransferPolicy.ElevenStrength(owner);

        return clubs
            .Where(c => c.Id != owner.Id
                        && c.Id != userTeamId
                        && SquadLimits.CanBuy(c)
                        && AiTransferPolicy.ElevenStrength(c) < ownStrength
                        && WouldStart(player, c))
            .OrderByDescending(AiTransferPolicy.ElevenStrength)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    /// <summary>Sends him to the host. He keeps his contract and his wage.</summary>
    public static void Lend(Player player, Team owner, Team host)
    {
        owner.Players.Remove(player);
        owner.PlayersOnLoan++;

        player.LeaveLineup();
        player.TeamId = host.Id;
        player.LoanedFromTeamId = owner.Id;

        if (!host.Players.Contains(player))
            host.Players.Add(player);
    }

    /// <summary>Brings him back to the club that owns him.</summary>
    public static void Return(Player player, Team host, Team owner)
    {
        host.Players.Remove(player);
        owner.PlayersOnLoan = Math.Max(0, owner.PlayersOnLoan - 1);

        player.LeaveLineup();
        player.TeamId = owner.Id;
        player.LoanedFromTeamId = null;

        if (!owner.Players.Contains(player))
            owner.Players.Add(player);
    }

    /// <summary>The record of a loan, kept with the transfers.</summary>
    public static Transfer Record(
        Season season, Player player, Team owner, Team host, TransferWindow window) => new()
    {
        Id = Guid.NewGuid(),
        SeasonId = season.Id,
        PlayerId = player.Id,
        PlayerName = player.Name,
        FromTeamId = owner.Id,
        FromTeamName = owner.Name,
        ToTeamId = host.Id,
        ToTeamName = host.Name,
        Amount = 0m,
        Week = season.CurrentWeek,
        Year = season.Year,
        Window = window,
        IsLoan = true,
        CompletedAt = DateTime.UtcNow
    };
}
