using Microsoft.AspNetCore.Builder;
using OnlineHotelBooking.Application.Interfaces;
using OnlineHotelBooking.Domain;

namespace OnlineHotelBooking.Web.Services;

/// <summary>Addresses that send a file instead of a page. Only administrators can open them.</summary>
public static class ExportEndpoints
{
    public static void MapExports(this WebApplication app)
    {
        var admin = app.MapGroup("/admin/export")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));

        admin.MapGet("/audit-logs", async ([AsParameters] AuditExportFilters filters, IAuditService audit) =>
        {
            var file = await audit.ExportAsync(new AuditQuery
            {
                From = filters.From,
                To = filters.To,
                UserId = filters.UserId,
                Type = filters.Type
            });
            return Results.File(file, "text/csv", "audit-logs.csv");
        });
    }

    private record AuditExportFilters(DateTime? From, DateTime? To, string? UserId, string? Type);
}