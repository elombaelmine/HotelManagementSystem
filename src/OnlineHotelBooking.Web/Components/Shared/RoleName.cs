using OnlineHotelBooking.Domain;

namespace OnlineHotelBooking.Web.Components.Shared;

/// <summary>How a role is written and coloured on the screen.</summary>
public static class RoleNames
{
    public static string Label(string role) => role == Roles.HotelManager ? "Hotel manager" : role;

    public static string Color(string role) => role switch
    {
        Roles.Administrator => "badge-navy",
        Roles.HotelManager => "badge-blue",
        _ => "badge-info"
    };
}