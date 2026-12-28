using System.Globalization;
using System.Text;

namespace OnlineHotelBooking.Application.Common;

/// <summary>Writes a table as a CSV file that Excel can open.</summary>
public static class Csv
{
    public static byte[] Create(IEnumerable<object?[]> rows)
    {
        // Excel expects ";" on a French computer and "," on an English one.
        var separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        var text = new StringBuilder();
        foreach (var row in rows)
        {
            text.AppendLine(string.Join(separator, row.Select(ToCell)));
        }

        // The preamble tells Excel that the file is UTF-8, so é and è stay correct.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string ToCell(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";

        // Excel runs a text that starts with one of these signs as a formula. The apostrophe stops it.
        if (value is string && text.Length > 0 && "=+-@\t\r".Contains(text[0]))
        {
            text = "'" + text;
        }

        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}