using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Manager;

/// <summary>Shared checks of the hotel manager services.</summary>
internal static class ManagerScope
{
    /// <summary>
    /// Every manager service starts with this call: a manager only works on the hotels
    /// assigned to them. Returns the user id of the manager.
    /// </summary>
    public static async Task<string> EnsureManagesAsync(ApplicationDbContext db, ICurrentUser currentUser, int hotelId)
    {
        var userId = await currentUser.GetUserIdAsync()
            ?? throw new UnauthorizedAccessException("You must be logged in.");

        var manages = await db.Hotels.AnyAsync(h => h.Id == hotelId && h.ManagerId == userId);
        if (!manages)
        {
            throw new UnauthorizedAccessException("This hotel is not assigned to you.");
        }

        return userId;
    }

    /// <summary>Adds a line to the audit log. The caller saves the context.</summary>
    public static void Audit(ApplicationDbContext db, TimeProvider clock, string userId,
        string action, string entityName, object entityId)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString() ?? string.Empty,
            Timestamp = clock.GetUtcNow().UtcDateTime
        });
    }

    /// <summary>Keeps the page number and the page size inside sensible limits.</summary>
    public static (int Page, int Size) ClampPage(int page, int size, int totalCount)
    {
        var safeSize = Math.Clamp(size, 1, 100);
        var pages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safeSize));
        return (Math.Clamp(page, 1, pages), safeSize);
    }
}
