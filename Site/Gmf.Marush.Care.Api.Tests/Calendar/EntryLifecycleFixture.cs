using System.Net;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>What creating and deleting calendar entries does to appointments (CalendarModificationRepository, CalendarEntryAppointments).</summary>
public sealed class EntryLifecycleFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public EntryLifecycleFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task CreateApprovedSerbianAppointment()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0651111111", "0652222222"] };
        var client = await desk.NewClient(card);
        var day = new DateOnly(2031, 5, 6);

        var status = await desk.Place(CalendarEntryBody.ForCustomer(client, day, SalonHours.Eleven, SalonHours.Noon));

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Approved.Value, client, "0651111111", day, SalonHours.Eleven, SalonHours.Noon);
        var placed = await _stored.Placement(status, await _stored.SingleForEmail(card.Email));
        placed.ShouldEqual(expected);
    }

    [Test]
    public async Task CreateNothingForUnknownClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var unknownClient = Guid.NewGuid();

        var status = await desk.Place(CalendarEntryBody.ForCustomer(unknownClient, new DateOnly(2031, 5, 7), SalonHours.Eleven, SalonHours.Noon));

        var placed = await _stored.Placement(status, (await _stored.ForCustomer(unknownClient)).SingleOrDefault());
        placed.ShouldEqual(PlacedAppointment.Nothing(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task KeepRequestRequestedForChosenClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var chosenClient = await desk.NewClient(card);
        var request = await _site.Request(OnlineBooking.OnWeekday(5, SalonHours.Noon), Language.English);
        var day = new DateOnly(2031, 5, 8);

        var status = await desk.Place(CalendarEntryBody.FromRequest(request, day, new TimeOnly(15, 0), new TimeOnly(16, 30)) with { CustomerId = chosenClient });

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Requested.Value, chosenClient, card.Phones[0], day, new TimeOnly(15, 0), new TimeOnly(16, 30))
            with
        { Language = Language.English, BookedOnline = true };
        var placed = await _stored.Placement(status, await _stored.ById(request));
        placed.ShouldEqual(expected);
    }

    [Test]
    public async Task StoreRequestAndEntryAsBelgradeInstants()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var booking = OnlineBooking.OnWeekday(7, SalonHours.Noon);
        var day = WireFormat.ParseDate(booking.Date);
        var request = await _site.Request(booking);

        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), day, new TimeOnly(15, 0), new TimeOnly(16, 0));

        var stored = new StoredStarts(await StartOf(request), await StartOf(visit.AppointmentId));
        stored.ShouldEqual(new StoredStarts(StoredTime.Of(day, SalonHours.Noon), StoredTime.Of(day, new TimeOnly(15, 0))));
    }

    /// <remarks>Written-out instants, so a wrong salon time zone fails even though other expectations reuse it.</remarks>
    [TestCaseSource(typeof(StoredInstantSource), nameof(StoredInstantSource.Cases))]
    public async Task StoreSalonTimeAsUtcInstant(StoredInstantData instant)
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), instant.Day, new TimeOnly(14, 0), new TimeOnly(15, 0));

        var stored = await StartOf(visit.AppointmentId);
        stored.ShouldEqual(instant.ExpectedStart);
    }

    [Test]
    public async Task DeleteAppointmentWithoutEmailingClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var booking = OnlineBooking.OnWeekday(6, SalonHours.OneHourAfterNoon);
        var request = await _site.Request(booking);
        await desk.Schedule(CalendarEntryBody.FromRequest(request, new DateOnly(2031, 5, 9), SalonHours.OneHourAfterNoon, new TimeOnly(14, 0)));
        var mark = _factory.Emails.Mark();

        var status = await desk.Delete((await _stored.EntriesFor(request)).Single().Id);

        var deleted = new DeletedEntry(status, await _stored.ById(request) is not null, (await _stored.EntriesFor(request)).Count,
            _factory.Emails.DeliveredToSince(mark, booking.Email).Count);
        deleted.ShouldEqual(DeletedEntry.Silently());
    }

    [Test]
    public async Task NotFindUnknownEntryToDelete()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Delete(Guid.NewGuid());

        status.ShouldEqual(HttpStatusCode.NotFound);
    }

    private async Task<string?> StartOf(Guid appointmentId) => await _stored.ById(appointmentId) is { } stored ? StoredTime.Text(stored.ScheduledFor) : null;
}
