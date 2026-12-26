using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using OnlineHotelBooking.Application.Interfaces;

namespace OnlineHotelBooking.Web.Security;

/// <summary>Tells the services who is logged in, from the authentication state of the circuit.</summary>
public sealed class CurrentUser(AuthenticationStateProvider authenticationStateProvider) : ICurrentUser
{
    public async Task<string?> GetUserIdAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
