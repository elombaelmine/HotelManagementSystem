namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>Tells the services who is logged in. The website knows it, so the website implements it.</summary>
public interface ICurrentUser
{
    /// <summary>The id of the account, or null when nobody is logged in.</summary>
    Task<string?> GetIdAsync();
}