using Microsoft.AspNetCore.Components;
using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Web.Components.Pages.Manager;

/// <summary>
/// What every manager page needs: the hotel chosen in the picker, a place for error and success
/// messages, and one way to run an action and turn business-rule errors into a message.
/// </summary>
public abstract class ManagerPageBase : ComponentBase
{
    /// <summary>The hotel chosen in the hotel picker; 0 until a hotel is available.</summary>
    protected int HotelId { get; private set; }

    protected string? Error { get; set; }

    protected string? Notice { get; set; }

    /// <summary>Connected to the HotelSelected parameter of the HotelPicker component.</summary>
    protected async Task HotelSelectedAsync(int hotelId)
    {
        HotelId = hotelId;
        Error = null;
        Notice = null;
        await RunAsync(OnHotelChangedAsync);
    }

    /// <summary>Reload the data of the page for <see cref="HotelId"/>.</summary>
    protected virtual Task OnHotelChangedAsync() => Task.CompletedTask;

    /// <summary>Runs an action; a broken business rule becomes a message instead of a crash.</summary>
    protected async Task<bool> RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (ManagerRuleException ex)
        {
            Error = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            Error = "This hotel is not assigned to your account.";
        }

        return false;
    }
}
