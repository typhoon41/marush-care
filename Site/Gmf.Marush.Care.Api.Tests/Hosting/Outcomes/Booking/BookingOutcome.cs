using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>Everything one booking attempt left behind: the answer, the rows it stored and the developer emails it raised.</summary>
public sealed record BookingOutcome(HttpStatusCode Status, int StoredBookings, IReadOnlyList<string> DeveloperEmailSubjects)
{
    public static BookingOutcome Rejected(HttpStatusCode status) => new(status, 0, []);
}
