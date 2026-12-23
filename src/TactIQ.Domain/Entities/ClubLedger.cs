namespace TactIQ.Domain.Entities;

/// <summary>
/// A season of a club's money, by where it came from and where it went. The
/// budget is the running total; this says how it got there. A club keeps the
/// season being played and the one before it.
/// </summary>
public class ClubLedger
{
    // In.
    /// <summary>The part of the income paid every week: television and the like.</summary>
    public decimal Income { get; set; }
    public decimal Gate { get; set; }
    /// <summary>League results, final position and cup rounds.</summary>
    public decimal Prizes { get; set; }
    public decimal Sales { get; set; }
    /// <summary>Money the board put in at the manager's request.</summary>
    public decimal BoardGrants { get; set; }
    /// <summary>The shirt sponsor: the signing fee and the bonuses its deal pays.</summary>
    public decimal Sponsor { get; set; }

    // Out.
    public decimal Wages { get; set; }
    public decimal Purchases { get; set; }
    /// <summary>Stands paid for.</summary>
    public decimal Building { get; set; }
    public decimal Scouting { get; set; }
    /// <summary>Wages of the backroom staff above ordinary.</summary>
    public decimal Staff { get; set; }

    public decimal TotalIn => Income + Gate + Prizes + Sales + BoardGrants + Sponsor;
    public decimal TotalOut => Wages + Purchases + Building + Scouting + Staff;
    public decimal Balance => TotalIn - TotalOut;
}
