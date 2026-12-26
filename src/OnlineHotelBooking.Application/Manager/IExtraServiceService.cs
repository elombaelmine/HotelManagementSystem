using System.ComponentModel.DataAnnotations;

using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Catalogue of paid extras (breakfast, laundry, spa...). Screen 26, FR-35.</summary>
public interface IExtraServiceService
{
    Task<PagedResult<ExtraServiceRow>> GetPageAsync(int hotelId, ExtraServiceQuery query);

    /// <summary>Creates the service when <paramref name="serviceId"/> is null, otherwise updates it.</summary>
    Task SaveAsync(int hotelId, int? serviceId, ExtraServiceInput input);

    Task SetActiveAsync(int hotelId, int serviceId, bool isActive);

    /// <summary>Refused when guests already consumed the service: deactivate it instead.</summary>
    Task DeleteAsync(int hotelId, int serviceId);
}

public record ExtraServiceQuery(string? Search = null, bool? Active = null, int Page = 1, int PageSize = 10);

public record ExtraServiceRow(int Id, string Name, string Description, decimal UnitPrice, bool IsActive, int TimesUsed);

public class ExtraServiceInput
{
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "The description can have 500 characters at most.")]
    public string Description { get; set; } = string.Empty;

    [Range(0, 100_000_000, ErrorMessage = "Enter a price of 0 or more.")]
    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;
}
