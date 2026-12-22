namespace OnlineHotelBooking.Application.Common;

/// <summary>One page of a list, plus what the Pager component needs to draw its buttons.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
