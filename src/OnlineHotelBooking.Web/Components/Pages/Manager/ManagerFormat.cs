using System.Globalization;
using Microsoft.JSInterop;

namespace OnlineHotelBooking.Web.Components.Pages.Manager;

/// <summary>The same number, date and money formats on every manager screen.</summary>
public static class ManagerFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Money(decimal value) => value.ToString("N0", Inv) + " FCFA";

    public static string Date(DateTime value) => value.ToString("dd MMM yyyy", Inv);

    public static string Percent(double value) => value.ToString("0.#", Inv) + "%";

    public static string Number(double value, string format = "0.0") => value.ToString(format, Inv);

    /// <summary>12 450 000 becomes 12.5M, 45 000 becomes 45K: short labels for chart axes.</summary>
    public static string Short(double value) => Math.Abs(value) switch
    {
        >= 1_000_000 => (value / 1_000_000).ToString("0.#", Inv) + "M",
        >= 1_000 => (value / 1_000).ToString("0.#", Inv) + "K",
        _ => value.ToString("0.#", Inv)
    };

    /// <summary>Downloads text as a file in the browser (used for the CSV exports).</summary>
    public static async Task DownloadTextAsync(IJSRuntime js, string fileName, string content, string mimeType = "text/csv")
    {
        // The script sits next to HotelReservations.razor and is shared by the manager screens.
        await using var module = await js.InvokeAsync<IJSObjectReference>(
            "import", "./Components/Pages/Manager/HotelReservations.razor.js");
        await module.InvokeVoidAsync("downloadTextFile", fileName, content, mimeType);
    }

    public static async Task PrintAsync(IJSRuntime js)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>(
            "import", "./Components/Pages/Manager/HotelReservations.razor.js");
        await module.InvokeVoidAsync("printPage");
    }
}
