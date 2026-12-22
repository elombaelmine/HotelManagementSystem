using System.Security.Claims;
using OnlineHotelBooking.Domain;

namespace OnlineHotelBooking.Web.Security;

/// <summary>The first page of each role.</summary>
public static class RoleHome
{
    public static string For(ClaimsPrincipal user) => For(user.IsInRole);

    public static string For(ICollection<string> roles) => For(roles.Contains);

    private static string For(Func<string, bool> hasRole)
    {
        if (hasRole(Roles.Administrator)) return "/admin";
        if (hasRole(Roles.HotelManager)) return "/manager";
        if (hasRole(Roles.Receptionist)) return "/reception";
        if (hasRole(Roles.Customer)) return "/customer";
        return "/";
    }
}
