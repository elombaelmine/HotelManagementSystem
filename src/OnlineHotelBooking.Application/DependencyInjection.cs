using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace OnlineHotelBooking.Application;

public static class DependencyInjection
{
    /// <summary>Register every business service here, one line per service.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Shared logic, used by the search, online bookings and walk-ins.
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<ICancellationPolicy, CancellationPolicy>();
        services.AddScoped<IHotelAdminService, HotelAdminService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IHotelCatalogService, HotelCatalogService>();
        return services;
    }
}