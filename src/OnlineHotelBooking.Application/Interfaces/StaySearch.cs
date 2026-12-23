namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>The dates and the guests of a stay, as the visitor chooses them. Rules: BR-01, BR-07.</summary>
public class StaySearch
{
    public const int MaxNights = 30;
    public const int MaxRooms = 5;
    public const int MaxAdults = 20;
    public const int MaxChildren = 10;

    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Adults { get; set; } = 2;
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;

    public int Nights => (CheckOut.Date - CheckIn.Date).Days;
    public int Guests => Adults + Children;

    /// <summary>What is wrong with the search, or null when it is fine.</summary>
    public string? GetError(DateTime today)
    {
        if (CheckIn.Date < today.Date)
        {
            return "The check-in date cannot be in the past.";
        }

        if (CheckOut.Date <= CheckIn.Date)
        {
            return "The check-out date must be after the check-in date.";
        }

        if (Nights > MaxNights)
        {
            return $"A stay can last {MaxNights} nights at most.";
        }

        if (Adults is < 1 or > MaxAdults || Children is < 0 or > MaxChildren || Rooms is < 1 or > MaxRooms)
        {
            return "Check the number of guests and rooms.";
        }

        return null;
    }
}