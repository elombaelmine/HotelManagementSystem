namespace OnlineHotelBooking.Application.Common;

/// <summary>
/// A hotel manager tried something the business rules forbid (duplicate room number,
/// overlapping prices...). The message is written for the user and can be shown as is.
/// </summary>
public class ManagerRuleException(string message) : Exception(message);
