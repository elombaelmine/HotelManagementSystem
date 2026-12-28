using OnlineHotelBooking.Application.Interfaces;

namespace OnlineHotelBooking.Web.Components.Shared;

/// <summary>One colour of a chart: a name and one value for each label.</summary>
public record ChartSeries(string Name, string Color, IReadOnlyList<decimal> Values)
{
    /// <summary>These four stay different for colour-blind people. More colours would be hard to tell apart.</summary>
    private static readonly string[] Colors = ["var(--chart-1)", "var(--chart-2)", "var(--chart-3)", "var(--chart-4)"];

    /// <summary>One series per hotel. After four hotels, the others are added up in a grey series.</summary>
    /// <param name="allHotels">Every hotel, so a hotel keeps its colour when the filters change.</param>
    /// <param name="getValue">Calculates the value of one month, for one hotel or for several.</param>
    public static List<ChartSeries> PerHotel(GroupReport report, IReadOnlyList<ReportHotel> allHotels,
        Func<IEnumerable<HotelMonth>, decimal> getValue)
    {
        var firstHotels = allHotels.Take(Colors.Length).Select(h => h.Id).ToList();
        var series = new List<ChartSeries>();
        var others = new List<HotelReport>();

        foreach (var hotel in report.Hotels)
        {
            var position = firstHotels.IndexOf(hotel.Id);
            if (position < 0)
            {
                others.Add(hotel);
            }
            else
            {
                series.Add(Create(hotel.Name, Colors[position], [hotel]));
            }
        }

        if (others.Count > 0)
        {
            series.Add(Create(others.Count == 1 ? others[0].Name : "Other hotels", "var(--chart-other)", others));
        }

        return series;

        ChartSeries Create(string name, string color, List<HotelReport> hotels) =>
            new(name, color, report.Months.Select((_, i) => getValue(hotels.Select(h => h.Months[i]))).ToList());
    }
}