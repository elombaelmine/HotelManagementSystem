using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Domain.Enums;

namespace OnlineHotelBooking.Web.Security;

/// <summary>
/// Re-checks an open page's user from time to time, so an account that was disabled
/// or had its password changed does not stay connected.
/// </summary>
public class RevalidatingUserStateProvider(ILoggerFactory loggerFactory, IServiceScopeFactory scopeFactory)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(5);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.GetUserAsync(authenticationState.User);
        if (user is null || user.Status != UserStatus.Active)
        {
            return false;
        }

        var stampInCookie = authenticationState.User.FindFirstValue(
            userManager.Options.ClaimsIdentity.SecurityStampClaimType);
        return stampInCookie == await userManager.GetSecurityStampAsync(user);
    }
}
