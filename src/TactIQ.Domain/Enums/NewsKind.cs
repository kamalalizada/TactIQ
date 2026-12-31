namespace TactIQ.Domain.Enums;

/// <summary>
/// What a news item is about. Stored as a number, so a new kind goes at the end.
/// </summary>
public enum NewsKind
{
    Injury = 0,
    Suspension = 1,
    Signing = 2,
    Sale = 3,
    BigTransfer = 4,
    Offer = 5,
    Window = 6,
    Contracts = 7,
    Board = 8,
    Dismissed = 9,
    Trophy = 10,
    SeasonReview = 11,
    Departure = 12,
    Loan = 13,
    Scouting = 14,
    Promotion = 15,
    JobOffer = 16,
    TransferRequest = 17,
    Stadium = 18,
    Promise = 19,
    Development = 20,
    TeamOfTheWeek = 21,
    Achievement = 22,
    Academy = 23,
    MidSeason = 24,
    PlayerOfTheMonth = 25,

    /// <summary>How the manager did in the decisive moments of the week's matches.</summary>
    DecisiveMoments = 26
}
