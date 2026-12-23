using System.Globalization;

namespace OnlineHotelBooking.Web.Components.Shared;

/// <summary>Writes amounts and percentages the same way on every screen.</summary>
public static class Formats
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>18,450,000 FCFA</summary>
    public static string Money(decimal amount) => amount.ToString("N0", Culture) + " FCFA";

    /// <summary>18.5M or 250K, when there is little space.</summary>
    public static string ShortMoney(decimal amount) => amount switch
    {
        >= 1_000_000 => (amount / 1_000_000).ToString("0.#", Culture) + "M",
        >= 1_000 => (amount / 1_000).ToString("0.#", Culture) + "K",
        _ => amount.ToString("0", Culture)
    };

    /// <summary>0.784 becomes 78.4%.</summary>
    public static string Percent(decimal rate) => (rate * 100).ToString("0.#", Culture) + "%";

    /// <summary>1 Jul 2026</summary>
    public static string Date(DateTime date) => date.ToString("d MMM yyyy", Culture);

    /// <summary>Jul 26</summary>
    public static string Month(DateTime month) => month.ToString("MMM yy", Culture);

    public static string Number(decimal value) => value.ToString("N0", Culture);

    /// <summary>A rating out of 5, or a dash when nobody wrote a review.</summary>
    public static string Rating(double? rating) => rating is null ? "–" : rating.Value.ToString("0.0", Culture) + " / 5";
}