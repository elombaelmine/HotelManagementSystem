using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Reviews written by the guests of the assigned hotel. Screen 28, FR-38.</summary>
public interface IHotelReviewService
{
    /// <summary>Average and number of reviews per rating, for the whole hotel.</summary>
    Task<ReviewSummary> GetSummaryAsync(int hotelId);

    Task<PagedResult<ReviewItem>> GetPageAsync(int hotelId, ReviewQuery query);
}

public enum ReviewSort { Newest, Oldest, HighestRating, LowestRating }

public record ReviewQuery(
    int? Rating = null,
    DateTime? From = null,
    DateTime? To = null,
    ReviewSort Sort = ReviewSort.Newest,
    int Page = 1,
    int PageSize = 6);

/// <param name="Average">From 1 to 5, 0 when there is no review.</param>
/// <param name="Distribution">Number of reviews for each rating from 1 to 5.</param>
public record ReviewSummary(int Count, double Average, IReadOnlyDictionary<int, int> Distribution);

public record ReviewItem(
    int Id, string GuestName, int Rating, string Comment, DateTime ReviewDate,
    DateTime CheckIn, DateTime CheckOut, string RoomType);
