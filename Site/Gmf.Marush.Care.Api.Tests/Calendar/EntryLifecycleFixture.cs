using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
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
    public async Task ShouldCreateAnApprovedSerbianAppointmentWithoutARequest()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0651111111", "0652222222"] };
        var client = await desk.NewClient(card);

        var status = await desk.Place(CalendarEntryBody.ForCustomer(client, new DateOnly(2031, 5, 6), new TimeOnly(11, 0), new TimeOnly(12, 0)));

        var appointment = await _stored.SingleForEmail(card.Email);
        var actual = new { Status = appointment.Status.Id, appointment.CustomerId, appointment.Language, appointment.BookedOnline };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(actual, Is.EqualTo(new { Status = AppointmentStatus.Approved.Value, CustomerId = client, Language = (string?)"sr", BookedOnline = false }).UsingPropertiesComparer());
            Assert.That(card.Phones, Does.Contain(appointment.Phone));
            Assert.That(await _stored.EntriesFor(appointment.Id), Has.Exactly(1).Items);
        }
    }

    [Test]
    public async Task ShouldCreateNothingForAnUnknownClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var unknownClient = Guid.NewGuid();

        var status = await desk.Place(CalendarEntryBody.ForCustomer(unknownClient, new DateOnly(2031, 5, 7), new TimeOnly(11, 0), new TimeOnly(12, 0)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await _stored.ForCustomer(unknownClient), Is.Empty);
        }
    }

    // Once on the calendar, the time is stored as wall-clock time with a zero offset (reviewed as wrong; Phase 5 unifies it).
    [Test]
    public async Task ShouldKeepAPlacedRequestRequestedAndMoveItToTheChosenClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var chosenClient = await desk.NewClient();
        var request = await _site.Request(OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(12, 0)), "en");
        var day = new DateOnly(2031, 5, 8);

        var status = await desk.Place(CalendarEntryBody.FromRequest(request, day, new TimeOnly(15, 0), new TimeOnly(16, 30)) with { CustomerId = chosenClient });

        var placed = await _stored.ById(request);
        var actual = new { Status = placed?.Status.Id, placed?.BookedOnline, placed?.CustomerId, placed?.Language, placed?.ScheduledFor, placed?.ExpectedEndTime };
        var expected = new
        {
            Status = (Guid?)AppointmentStatus.Requested.Value,
            BookedOnline = (bool?)true,
            CustomerId = (Guid?)chosenClient,
            Language = (string?)"en",
            ScheduledFor = (DateTimeOffset?)new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero),
            ExpectedEndTime = (DateTimeOffset?)new DateTimeOffset(day, new TimeOnly(16, 30), TimeSpan.Zero)
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());
            Assert.That(await _stored.EntriesFor(request), Has.Exactly(1).Items);
        }
    }

    [Test]
    public async Task ShouldDeleteTheAppointmentWithoutEmailingTheClient()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(13, 0));
        var request = await _site.Request(booking);
        _ = await desk.Place(CalendarEntryBody.FromRequest(request, new DateOnly(2031, 5, 9), new TimeOnly(13, 0), new TimeOnly(14, 0)));
        var emailsBefore = _factory.Emails.DeliveredTo(booking.Email).Count;

        var status = await desk.Delete((await _stored.EntriesFor(request)).Single().Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await _stored.ById(request), Is.Null);
            Assert.That(await _stored.EntriesFor(request), Is.Empty);
            Assert.That(_factory.Emails.DeliveredTo(booking.Email), Has.Count.EqualTo(emailsBefore));
        }
    }

    [Test]
    public async Task ShouldNotFindAnUnknownEntryToDelete()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Delete(Guid.NewGuid());

        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
