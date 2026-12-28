using Microsoft.AspNetCore.Components;
using OnlineHotelBooking.Application.Interfaces;

namespace OnlineHotelBooking.Web.Components.Shared;

/// <summary>The base of the pages that read the dates and guests in their address: <c>@inherits StayPage</c>.</summary>
public abstract class StayPage : ComponentBase
{
    [Inject] protected TimeProvider Clock { get; set; } = default!;

    [SupplyParameterFromQuery] public string? CheckIn { get; set; }
    [SupplyParameterFromQuery] public string? CheckOut { get; set; }
    [SupplyParameterFromQuery] public string? Adults { get; set; }
    [SupplyParameterFromQuery] public string? Children { get; set; }
    [SupplyParameterFromQuery] public string? Rooms { get; set; }

    protected DateTime Today => Clock.GetLocalNow().Date;

    protected StaySearch ReadStay() => StayLinks.Read(CheckIn, CheckOut, Adults, Children, Rooms, Today);
}