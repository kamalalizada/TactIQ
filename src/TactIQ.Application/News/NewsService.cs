using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.News;

public record NewsItemDto(
    Guid Id,
    int Year,
    int Week,
    NewsKind Kind,
    string Headline,
    string? Body,
    bool AboutMyClub,
    bool IsRead);

public record NewsFeedDto(int Unread, IReadOnlyList<NewsItemDto> Items);

public interface INewsService
{
    Task<NewsFeedDto> GetAsync(string userId, Guid seasonId, int take, CancellationToken ct = default);

    Task MarkReadAsync(string userId, Guid seasonId, CancellationToken ct = default);
}

/// <summary>Reads the feed the <see cref="Newsroom"/> writes.</summary>
public class NewsService(IAppDbContext db) : INewsService
{
    public const int MaxTake = 100;

    public async Task<NewsFeedDto> GetAsync(string userId, Guid seasonId, int take, CancellationToken ct = default)
    {
        await EnsureOwnedAsync(userId, seasonId, ct);

        var feed = db.NewsItems.AsNoTracking().Where(n => n.SeasonId == seasonId);
        var unread = await feed.CountAsync(n => !n.IsRead, ct);

        var items = await feed
            // Newest week first; within a week, in the order it was written,
            // which puts his club's news ahead of the world's.
            .OrderByDescending(n => n.Year).ThenByDescending(n => n.Week).ThenBy(n => n.CreatedAt)
            .Take(Math.Clamp(take, 1, MaxTake))
            .Select(n => new NewsItemDto(
                n.Id, n.Year, n.Week, n.Kind, n.Headline, n.Body, n.TeamId != null, n.IsRead))
            .ToListAsync(ct);

        return new NewsFeedDto(unread, items);
    }

    public async Task MarkReadAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        await EnsureOwnedAsync(userId, seasonId, ct);

        var unread = await db.NewsItems
            .Where(n => n.SeasonId == seasonId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var item in unread)
            item.IsRead = true;

        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureOwnedAsync(string userId, Guid seasonId, CancellationToken ct)
    {
        if (!await db.Seasons.AnyAsync(s => s.Id == seasonId && s.UserId == userId, ct))
            throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }
}
