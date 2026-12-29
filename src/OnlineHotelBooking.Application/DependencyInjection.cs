using Microsoft.Extensions.DependencyInjection;
using OnlineHotelBooking.Application.Manager;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;

namespace OnlineHotelBooking.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Register every business service here.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Receptionist services
        services.AddScoped<IReceptionistService, ReceptionistService>();

        // Shared hotel management services
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<ICancellationPolicy, CancellationPolicy>();

        // Hotel administration services
        services.AddScoped<IHotelAdminService, HotelAdminService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IHotelCatalogService, HotelCatalogService>();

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
