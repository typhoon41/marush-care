using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>What creating and deleting calendar entries does to appointments (CalendarModificationRepository, CalendarEntryAppointments).</summary>
public sealed class EntryLifecycleTests
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;

    public EntryLifecycleTests()
    {
        _stored = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule049_AnEntryWithoutARequest_CreatesAnApprovedSerbianAppointmentForTheClient()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var card = new CustomerCardBody { Phones = ["0651111111", "0652222222"] };
        var client = await _cards.Create(staff, card);

        using var response = await staff.Post("api/calendar/entry",
            CalendarEntryBody.ForCustomer(client, new DateOnly(2031, 5, 6), new TimeOnly(11, 0), new TimeOnly(12, 0)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var appointment = await _stored.SingleForEmail(card.Email);
        Assert.That(appointment.CustomerId, Is.EqualTo(client));
        Assert.That(appointment.Status.Id, Is.EqualTo(AppointmentStatus.Approved.Value));
        Assert.That(appointment.Language, Is.EqualTo("sr"));
        Assert.That(appointment.BookedOnline, Is.False);
        Assert.That(card.Phones, Does.Contain(appointment.Phone));
        Assert.That(await _stored.EntriesFor(appointment.Id), Has.Exactly(1).Items);
    }

    [Test]
    public async Task Rule049_AnEntryForAnUnknownClient_Returns404_AndCreatesNothing()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var unknownClient = Guid.NewGuid();

        using var response = await staff.Post("api/calendar/entry",
            CalendarEntryBody.ForCustomer(unknownClient, new DateOnly(2031, 5, 7), new TimeOnly(11, 0), new TimeOnly(12, 0)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await _stored.ForCustomer(unknownClient), Is.Empty);
    }

    [Test]
    public async Task Rule050_PlacingAnOnlineRequestOnTheCalendar_KeepsItRequested_AndMovesItToTheChosenClient()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var chosenClient = await _cards.Create(staff, new CustomerCardBody());
        var booking = OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(12, 0));
        using var visitor = _factory.CreateApiClient("en");
        using var booked = await visitor.Post("api/appointment", booking);
        var request = await _stored.SingleForEmail(booking.Email);
        var day = new DateOnly(2031, 5, 8);

        using var response = await staff.Post("api/calendar/entry",
            CalendarEntryBody.FromRequest(request.Id, day, new TimeOnly(15, 0), new TimeOnly(16, 30)) with { CustomerId = chosenClient });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var placed = await _stored.ById(request.Id);
        Assert.That(placed, Is.Not.Null);
        Assert.That(placed.Status.Id, Is.EqualTo(AppointmentStatus.Requested.Value));
        Assert.That(placed.BookedOnline, Is.True);
        Assert.That(placed.CustomerId, Is.EqualTo(chosenClient));
        Assert.That(placed.Language, Is.EqualTo("en"));
        // RULE-006: once on the calendar, the time is stored as wall-clock time with a zero offset.
        Assert.That(placed.ScheduledFor, Is.EqualTo(new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero)));
        Assert.That(placed.ExpectedEndTime, Is.EqualTo(new DateTimeOffset(day, new TimeOnly(16, 30), TimeSpan.Zero)));
        Assert.That(await _stored.EntriesFor(request.Id), Has.Exactly(1).Items);
    }

    [Test]
    public async Task Rule054_DeletingAnEntry_DeletesItsAppointment_WithoutEmailingTheClient()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(13, 0));
        using var visitor = _factory.CreateApiClient();
        using var booked = await visitor.Post("api/appointment", booking);
        var request = await _stored.SingleForEmail(booking.Email);
        using var placed = await staff.Post("api/calendar/entry",
            CalendarEntryBody.FromRequest(request.Id, new DateOnly(2031, 5, 9), new TimeOnly(13, 0), new TimeOnly(14, 0)));
        var entryId = (await _stored.EntriesFor(request.Id)).Single().Id;
        var emailsBefore = _factory.Emails.DeliveredTo(booking.Email).Count;

        using var response = await staff.Delete($"api/calendar/entry/{entryId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await _stored.ById(request.Id), Is.Null);
        Assert.That(await _stored.EntriesFor(request.Id), Is.Empty);
        Assert.That(_factory.Emails.DeliveredTo(booking.Email).Count, Is.EqualTo(emailsBefore));
    }

    [Test]
    public async Task Rule054_DeletingAnUnknownEntry_Returns404()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);

        using var response = await staff.Delete($"api/calendar/entry/{Guid.NewGuid()}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
