namespace OnlineHotelBooking.Web.Security;

/// <summary>
/// The hotel a manager is working on. One instance per browser tab (scoped), so the choice made
/// in the hotel picker stays the same when the manager moves from one screen to another.
/// </summary>
public sealed class ManagerHotelSelection
{
    public int? HotelId { get; set; }
}
