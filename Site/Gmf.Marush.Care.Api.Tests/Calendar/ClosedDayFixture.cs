using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>CalendarBooking: no new or moved entry on a Sunday or on a day marked non-working; past days stay open.</summary>
public sealed class ClosedDayFixture
{
    private static readonly DateOnly Sunday = new(2031, 6, 8);
    private static readonly DateOnly Wednesday = new(2031, 6, 11);
    private static readonly DateOnly Thursday = new(2031, 6, 12);
    private static readonly DateOnly Friday = new(2031, 6, 13);
    private static readonly DateOnly PastMonday = new(2025, 3, 3);

    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task RejectSunday()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Place(AtNoon(await desk.NewClient(), Sunday));

        status.ShouldEqual(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task RejectDayMarkedNonWorking()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        await desk.CloseDay(Wednesday);

        var status = await desk.Place(AtNoon(await desk.NewClient(), Wednesday));

        status.ShouldEqual(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task AcceptPastWorkingDay()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Place(AtNoon(await desk.NewClient(), PastMonday));

        status.ShouldEqual(HttpStatusCode.Created);
    }

    [Test]
    public async Task KeepUnmovedEntryEditable()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), Thursday, SalonHours.Noon, SalonHours.OneHourAfterNoon);
        await desk.CloseDay(Thursday);

        var status = await desk.Edit(visit.EntryId, visit.Entry with { Notes = "Otkazala telefonom." });

        status.ShouldEqual(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task RejectMoveToSunday()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), Friday, SalonHours.Eleven, SalonHours.Noon);

        var status = await desk.Edit(visit.EntryId, visit.Entry with { Date = WireFormat.Date(Sunday) });

        status.ShouldEqual(HttpStatusCode.Conflict);
    }

    private static CalendarEntryBody AtNoon(Guid client, DateOnly day) =>
        CalendarEntryBody.ForCustomer(client, day, SalonHours.Noon, SalonHours.OneHourAfterNoon);
}
