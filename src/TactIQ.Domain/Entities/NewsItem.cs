using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

/// <summary>
/// One line in the manager's news feed.
///
/// The text is written when the thing happens and kept as it was, so a feed
/// read later says what was true that week, not what is true now.
/// </summary>
public class NewsItem
{
    public Guid Id { get; set; }

    public Guid SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    /// <summary>The save year the item belongs to.</summary>
    public int Year { get; set; }

    /// <summary>The week it happened in; 0 for the summer between two seasons.</summary>
    public int Week { get; set; }

    public NewsKind Kind { get; set; }

    public string Headline { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>
    /// The manager's club when the item is about it; null for news from the
    /// rest of the football world.
    /// </summary>
    public Guid? TeamId { get; set; }

    public bool IsRead { get; set; }

    /// <summary>Orders the items written in one week as they were written.</summary>
    public DateTime CreatedAt { get; set; }
}
