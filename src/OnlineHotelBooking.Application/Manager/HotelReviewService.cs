using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

public sealed class HotelReviewService(
    IDbContextFactory<ApplicationDbContext> factory, ICurrentUser currentUser)
    : IHotelReviewService
{
    public async Task<ReviewSummary> GetSummaryAsync(int hotelId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var ratings = await db.Reviews.AsNoTracking()
            .Where(r => r.HotelId == hotelId)
            .Select(r => r.Rating)
            .ToListAsync();

        var distribution = Enumerable.Range(1, 5).ToDictionary(star => star, star => ratings.Count(r => r == star));
        var average = ratings.Count == 0 ? 0 : ratings.Average();
        return new ReviewSummary(ratings.Count, average, distribution);
    }

    public async Task<PagedResult<ReviewItem>> GetPageAsync(int hotelId, ReviewQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        await ManagerScope.EnsureManagesAsync(db, currentUser, hotelId);

        var reviews = db.Reviews.AsNoTracking().Where(r => r.HotelId == hotelId);

        if (query.Rating is { } rating)
        {
            reviews = reviews.Where(r => r.Rating == rating);
        }

        if (query.From is { } from)
        {
            var fromDate = from.Date;
            reviews = reviews.Where(r => r.ReviewDate >= fromDate);
        }

        if (query.To is { } to)
        {
            var beforeDate = to.Date.AddDays(1);
            reviews = reviews.Where(r => r.ReviewDate < beforeDate);
        }

        var total = await reviews.CountAsync();

        IOrderedQueryable<Review> ordered = query.Sort switch
        {
            ReviewSort.Oldest => reviews.OrderBy(r => r.ReviewDate).ThenBy(r => r.Id),
            ReviewSort.HighestRating => reviews.OrderByDescending(r => r.Rating).ThenByDescending(r => r.ReviewDate),
            ReviewSort.LowestRating => reviews.OrderBy(r => r.Rating).ThenByDescending(r => r.ReviewDate),
            _ => reviews.OrderByDescending(r => r.ReviewDate).ThenByDescending(r => r.Id)
        };

        var (page, size) = ManagerScope.ClampPage(query.Page, query.PageSize, total);
        var raw = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new
            {
                r.Id, r.Rating, r.Comment, r.ReviewDate,
                r.Customer.FirstName, r.Customer.LastName,
                r.Reservation.CheckInDate, r.Reservation.CheckOutDate,
                RoomType = r.Reservation.Rooms
                    .Where(l => l.Room.HotelId == hotelId)
                    .Select(l => l.Room.RoomType.Name)
                    .FirstOrDefault()
            })
            .ToListAsync();

        var items = raw
            .Select(r => new ReviewItem(r.Id, ShortName(r.FirstName, r.LastName), r.Rating, r.Comment, r.ReviewDate,
                r.CheckInDate, r.CheckOutDate, r.RoomType ?? string.Empty))
            .ToList();

        return new PagedResult<ReviewItem>(items, total, page, size);
    }

    /// <summary>"Jane Doe" becomes "Jane D.", so the manager sees who wrote it without the full name.</summary>
    private static string ShortName(string firstName, string lastName)
    {
        var initial = lastName.Length > 0 ? $" {lastName[0]}." : string.Empty;
        return (firstName + initial).Trim();
    }
}
