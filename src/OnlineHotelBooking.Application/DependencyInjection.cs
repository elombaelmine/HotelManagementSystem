using Microsoft.Extensions.DependencyInjection;
using OnlineHotelBooking.Application.Manager;

namespace OnlineHotelBooking.Application;

public static class DependencyInjection
{
    /// <summary>Register every business service here, one line per service.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Shared logic: uncomment each line when its class is written.
        // services.AddScoped<IAvailabilityService, AvailabilityService>();
        // services.AddScoped<IPricingService, PricingService>();
        // services.AddScoped<ICancellationPolicy, CancellationPolicy>();

        // Hotel manager (Manager folder of the Web project).
        services.AddScoped<IManagerHotelService, ManagerHotelService>();
        services.AddScoped<IRoomTypeService, RoomTypeService>();
        services.AddScoped<IRoomManagementService, RoomManagementService>();
        services.AddScoped<ISeasonalPriceService, SeasonalPriceService>();
        services.AddScoped<IExtraServiceService, ExtraServiceService>();
        services.AddScoped<IManagerReservationService, ManagerReservationService>();
        services.AddScoped<IHotelReviewService, HotelReviewService>();
        services.AddScoped<IManagerReportService, ManagerReportService>();

        return services;
    }
}
