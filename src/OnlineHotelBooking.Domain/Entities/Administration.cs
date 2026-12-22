using System.ComponentModel.DataAnnotations;

namespace OnlineHotelBooking.Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(100)]
    public string EntityName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string EntityId { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; }
}

/// <summary>Group-wide settings. The table holds a single row.</summary>
public class PlatformSetting
{
    public int Id { get; set; }

    /// <summary>Stored as a fraction: 0.1925 means 19.25 %.</summary>
    public decimal TaxRate { get; set; }

    public int FreeCancellationHours { get; set; }

    /// <summary>Stored as a fraction: 0.20 means 20 %.</summary>
    public decimal CancelFeeRate { get; set; }
}
