using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>Closing a club's books at the end of a season.</summary>
public static class ClubBooks
{
    /// <summary>The season just played becomes last season's, and a new one starts empty.</summary>
    public static void Close(Team club)
    {
        var played = club.Ledger;
        club.LastLedger = new ClubLedger
        {
            Income = played.Income,
            Gate = played.Gate,
            Prizes = played.Prizes,
            Sales = played.Sales,
            BoardGrants = played.BoardGrants,
            Wages = played.Wages,
            Purchases = played.Purchases,
            Building = played.Building,
            Scouting = played.Scouting,
            Staff = played.Staff,
            Sponsor = played.Sponsor
        };
        club.Ledger = new ClubLedger();
    }
}
