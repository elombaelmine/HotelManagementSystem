using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using OnlineHotelBooking.Application.Interfaces;

namespace OnlineHotelBooking.Web.Services;

/// <summary>Reads the logged-in user of the page, so the services can write it in the audit log.</summary>
public class CurrentUser(AuthenticationStateProvider authentication) : ICurrentUser
{
    public async Task<string?> GetIdAsync()
    {
        var state = await authentication.GetAuthenticationStateAsync();
        return state.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}