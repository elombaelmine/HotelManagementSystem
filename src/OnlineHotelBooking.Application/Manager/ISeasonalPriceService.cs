using System.ComponentModel.DataAnnotations;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Prices by room type and period. Screen 25, FR-10.</summary>
public interface ISeasonalPriceService
{
    /// <summary>Every period of the hotel, optionally for one room type, oldest first.</summary>
    Task<IReadOnlyList<SeasonalPriceRow>> GetAllAsync(int hotelId, int? roomTypeId = null);

    /// <summary>Creates the period when <paramref name="seasonalPriceId"/> is null, otherwise updates it.
    /// Two periods of the same room type must not overlap.</summary>
    Task SaveAsync(int hotelId, int? seasonalPriceId, SeasonalPriceInput input);

    Task DeleteAsync(int hotelId, int seasonalPriceId);

    /// <summary>Night-by-night price of a stay, to check the prices before saving them.</summary>
    Task<PricePreview> PreviewAsync(int hotelId, int roomTypeId, DateTime checkIn, DateTime checkOut);
}

public record SeasonalPriceRow(
    int Id, int RoomTypeId, string RoomTypeName, DateTime StartDate, DateTime EndDate,
    decimal Price, decimal? WeekendPrice, decimal BasePrice);

public class SeasonalPriceInput : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a room type.")]
    public int RoomTypeId { get; set; }

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(30);

    [Range(1, 100_000_000, ErrorMessage = "Enter a price per night above 0.")]
    public decimal Price { get; set; }

    /// <summary>Optional price for Friday and Saturday nights.</summary>
    [Range(1, 100_000_000, ErrorMessage = "Enter a weekend price above 0, or leave it empty.")]
    public decimal? WeekendPrice { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate.Date < StartDate.Date)
        {
            yield return new ValidationResult("The end date must not be before the start date.", [nameof(EndDate)]);
        }
    }
}

public record NightPrice(DateTime Night, decimal Price, string Source);

public record PricePreview(int Nights, decimal Total, IReadOnlyList<NightPrice> Details);
