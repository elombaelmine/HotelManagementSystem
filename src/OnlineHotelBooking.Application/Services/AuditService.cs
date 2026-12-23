using Microsoft.EntityFrameworkCore;
using OnlineHotelBooking.Application.Common;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain;
using OnlineHotelBooking.Domain.Entities;
using OnlineHotelBooking.Infrastructure.Data;

namespace OnlineHotelBooking.Application.Services;

public class AuditService(
    IDbContextFactory<ApplicationDbContext> factory,
    ICurrentUser currentUser,
    TimeProvider clock) : IAuditService
{
    /// <summary>The size of the Action column in the database.</summary>
    private const int MaxActionLength = 100;

    public async Task LogAsync(string type, string action, object entityId, string? userId = null)
    {
        userId ??= await currentUser.GetIdAsync();
        if (userId is null)
        {
            // Every entry needs a person. Without one there is nothing to record.
            return;
        }

        await using var db = await factory.CreateDbContextAsync();
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            EntityName = type,
            Action = action.Length <= MaxActionLength ? action : action[..MaxActionLength],
            EntityId = entityId.ToString() ?? "",
            Timestamp = clock.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync();
    }

    public async Task<PagedResult<AuditListItem>> GetEntriesAsync(AuditQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();

        var entries = Filter(db, query);
        var totalCount = await entries.CountAsync();
        var page = await entries
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<AuditListItem>(page.Select(ToListItem).ToList(), totalCount, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<AuditUser>> GetUsersAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Users
            .Where(u => db.AuditLogs.Any(a => a.UserId == u.Id))
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new AuditUser(u.Id, u.FirstName + " " + u.LastName))
            .ToListAsync();
    }

    public async Task<byte[]> ExportAsync(AuditQuery query)
    {
        await using var db = await factory.CreateDbContextAsync();
        var entries = await Filter(db, query).ToListAsync();

        List<object?[]> rows = [["Time", "User", "Role", "Type", "Details", "Target"]];
        rows.AddRange(entries.Select(ToListItem).Select(e => new object?[]
        {
            e.Time.ToString("yyyy-MM-dd HH:mm:ss"), e.UserName, e.Role, e.Type, e.Action, e.EntityId
        }));
        return Csv.Create(rows);
    }

    /// <summary>The entries that match the filters, newest first. Used by the table and by the export.</summary>
    private IQueryable<AuditLog> Filter(ApplicationDbContext db, AuditQuery query)
    {
        var entries = db.AuditLogs.Include(a => a.User).AsNoTracking();

        if (query.From is DateTime from)
        {
            var start = clock.ToUtc(from.Date);
            entries = entries.Where(a => a.Timestamp >= start);
        }

        if (query.To is DateTime to)
        {
            // "Before the next day" keeps the whole last day.
            var end = clock.ToUtc(to.Date.AddDays(1));
            entries = entries.Where(a => a.Timestamp < end);
        }

        if (!string.IsNullOrEmpty(query.UserId))
        {
            entries = entries.Where(a => a.UserId == query.UserId);
        }

        if (!string.IsNullOrEmpty(query.Type))
        {
            entries = entries.Where(a => a.EntityName == query.Type);
        }

        return entries.OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id);
    }

    private AuditListItem ToListItem(AuditLog entry)
    {
        var role = entry.User switch
        {
            Administrator => Roles.Administrator,
            HotelManager => Roles.HotelManager,
            Receptionist => Roles.Receptionist,
            _ => Roles.Customer
        };

        return new AuditListItem(entry.Id, clock.ToLocal(entry.Timestamp), entry.User.FullName, role,
            entry.EntityName, entry.Action, entry.EntityId);
    }
}