using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class SettingsService(IDbContextFactory<ApplicationDbContext> factory, IAuditService audit) : ISettingsService
{
    public async Task<SettingsInput> GetAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.PlatformSettings.SingleAsync();

        // The database stores fractions (0.1925), the screen shows percentages (19.25).
        return new SettingsInput
        {
            FreeCancellationHours = settings.FreeCancellationHours,
            CancelFeePercent = Math.Round(settings.CancelFeeRate * 100, 2),
            TaxPercent = Math.Round(settings.TaxRate * 100, 2)
        };
    }

    public async Task SaveAsync(SettingsInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.PlatformSettings.SingleAsync();

        settings.FreeCancellationHours = input.FreeCancellationHours;
        settings.CancelFeeRate = Math.Round(input.CancelFeePercent / 100, 4);
        settings.TaxRate = Math.Round(input.TaxPercent / 100, 4);
        await db.SaveChangesAsync();

        await audit.LogAsync(AuditTypes.Settings,
            $"Settings saved: free cancellation {input.FreeCancellationHours} h, fee {input.CancelFeePercent:0.##}%, tax {input.TaxPercent:0.##}%",
            settings.Id);
    }
}