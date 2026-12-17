using System.Globalization;

namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The API routes the Angular app and the owner's emails call.</summary>
public static class ApiRoute
{
    public const string Appointment = "api/appointment";
    public const string CalendarEntry = "api/calendar/entry";
    public const string CalendarNote = "api/calendar/note";
    public const string Customer = "api/customer";
    public const string AllCustomers = "api/customer/get-all";
    public const string CustomersByName = "api/customer/find-by-name";
    public const string Login = "api/user/login";
    public const string CreateUser = "api/user/create";
    public const string Decision = "api/appointment/decision";
    public const string DecisionPreview = "api/appointment/decision/preview";

    public static string CalendarEntryById(Guid entryId) => $"{CalendarEntry}/{entryId}";

    public static string CustomerById(Guid customerId) => $"{Customer}/{customerId}";

    public static string CalendarWeek(DateOnly weekStart) =>
        $"api/calendar/week?weekStart={weekStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

}
