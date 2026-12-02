using System.Net;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>What creating and deleting calendar entries does to appointments (CalendarModificationRepository, CalendarEntryAppointments).</summary>
public sealed class EntryLifecycleFixture
{
    private static readonly TimeOnly Eleven = new(11, 0);
    private static readonly TimeOnly Noon = new(12, 0);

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
    public async Task ShouldCreateAnApprovedSerbianAppointmentWithoutARequest()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0651111111", "0652222222"] };
        var client = await desk.NewClient(card);
        var day = new DateOnly(2031, 5, 6);

        var status = await desk.Place(CalendarEntryBody.ForCustomer(client, day, Eleven, Noon));

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Approved.Value, client, "0651111111", day, Eleven, Noon);
        Assert.That(await Placed(status, await _stored.SingleForEmail(card.Email)), Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldCreateNothingForAnUnknownClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var unknownClient = Guid.NewGuid();

        var status = await desk.Place(CalendarEntryBody.ForCustomer(unknownClient, new DateOnly(2031, 5, 7), Eleven, Noon));

        var placed = await Placed(status, (await _stored.ForCustomer(unknownClient)).SingleOrDefault());
        Assert.That(placed, Is.EqualTo(PlacedAppointment.Nothing(HttpStatusCode.NotFound)).UsingPropertiesComparer());
    }

    // Once on the calendar, the time is stored as wall-clock time with a zero offset (reviewed as wrong; Phase 5 unifies it).
    [Test]
    public async Task ShouldKeepAPlacedRequestRequestedAndMoveItToTheChosenClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var chosenClient = await desk.NewClient(card);
        var request = await _site.Request(OnlineBooking.On(BookingWindow.Weekday(5), Noon), "en");
        var day = new DateOnly(2031, 5, 8);

        var status = await desk.Place(CalendarEntryBody.FromRequest(request, day, new TimeOnly(15, 0), new TimeOnly(16, 30)) with { CustomerId = chosenClient });

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Requested.Value, chosenClient, card.Phones[0], day, new TimeOnly(15, 0), new TimeOnly(16, 30))
            with
        { Language = "en", BookedOnline = true };
        Assert.That(await Placed(status, await _stored.ById(request)), Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldDeleteTheAppointmentWithoutEmailingTheClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(13, 0));
        var request = await _site.Request(booking);
        await desk.Schedule(CalendarEntryBody.FromRequest(request, new DateOnly(2031, 5, 9), new TimeOnly(13, 0), new TimeOnly(14, 0)));
        var emailsBefore = _factory.Emails.DeliveredTo(booking.Email).Count;

        var status = await desk.Delete((await _stored.EntriesFor(request)).Single().Id);

        var deleted = new DeletedEntry(status, await _stored.ById(request) is not null, (await _stored.EntriesFor(request)).Count,
            _factory.Emails.DeliveredTo(booking.Email).Count - emailsBefore);
        Assert.That(deleted, Is.EqualTo(DeletedEntry.Silently()).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldNotFindAnUnknownEntryToDelete()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Delete(Guid.NewGuid());

        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private async Task<PlacedAppointment> Placed(HttpStatusCode status, Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments.AppointmentDto? appointment) =>
        PlacedAppointment.From(status, appointment, appointment is null ? 0 : (await _stored.EntriesFor(appointment.Id)).Count);
}
