using OnlineHotelBooking.Application.Common;

namespace OnlineHotelBooking.Application.Interfaces;

/// <summary>Writes and reads the audit log: who did what, and when. Rules: FR-33.</summary>
public interface IAuditService
{
    /// <summary>
    /// Adds one entry. Call it after an important action has been saved, for example:
    /// <c>await audit.LogAsync(AuditTypes.Reservation, $"Cancelled {reservation.Reference}", reservation.Id);</c>
    /// </summary>
    /// <param name="userId">Only needed at login, when the user is not known yet.</param>
    Task LogAsync(string type, string action, object entityId, string? userId = null);

    Task<PagedResult<AuditListItem>> GetEntriesAsync(AuditQuery query);

    /// <summary>The people who appear in the log, for the filter.</summary>
    Task<IReadOnlyList<AuditUser>> GetUsersAsync();

    /// <summary>All the entries that match the filters, as a CSV file.</summary>
    Task<byte[]> ExportAsync(AuditQuery query);
}

/// <summary>What an entry is about. It is saved in AuditLog.EntityName.</summary>
public static class AuditTypes
{
    public const string Login = "Login";
    public const string Reservation = "Reservation";
    public const string Account = "Account";
    public const string Hotel = "Hotel";
    public const string Settings = "Settings";

    public static readonly string[] All = [Login, Reservation, Account, Hotel, Settings];
}

/// <summary>One row of the audit table. The time is local.</summary>
public record AuditListItem(int Id, DateTime Time, string UserName, string Role, string Type, string Action, string EntityId);

public record AuditUser(string Id, string FullName);

/// <summary>The choices made in the toolbar. An empty filter means "show everything".</summary>
public class AuditQuery
{
    public DateTime? From { get; set; }

    /// <summary>The last day, included.</summary>
    public DateTime? To { get; set; }

    public string? UserId { get; set; }
    public string? Type { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}