namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>
/// Who is logged in. Services use it to apply the scope of the role,
/// for example "only the hotels of this manager".
/// </summary>
public interface ICurrentUser
{
    /// <summary>The Identity user id, or null when nobody is logged in.</summary>
    Task<string?> GetUserIdAsync();
}
