using System.ComponentModel.DataAnnotations;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>Reads and changes the settings of the whole platform. Rules: FR-34.</summary>
public interface ISettingsService
{
    Task<SettingsInput> GetAsync();

    Task SaveAsync(SettingsInput input);
}

/// <summary>The settings as people write them: 19.25 means 19.25 %.</summary>
public class SettingsInput
{
    [Range(0, 720, ErrorMessage = "Enter a number of hours from 0 to 720")]
    public int FreeCancellationHours { get; set; }

    [Range(0, 100, ErrorMessage = "Enter a percentage from 0 to 100")]
    public decimal CancelFeePercent { get; set; }

    [Range(0, 100, ErrorMessage = "Enter a percentage from 0 to 100")]
    public decimal TaxPercent { get; set; }
}