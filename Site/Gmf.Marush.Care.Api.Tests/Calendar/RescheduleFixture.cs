using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Events.Calendar;
using Gmf.Marush.Care.Domain.Events.User;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>PUT api/calendar/entry/{id}: a moved entry tells the client after the commit (CalendarService.UpdateEntry, AppointmentRescheduledHandler).</summary>
public sealed class RescheduleFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;

    public RescheduleFixture() => _stored = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldEmailTheClientTheOldAndNewTimeInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(card), new DateOnly(2031, 8, 4), new TimeOnly(11, 0), new TimeOnly(12, 0));
        var entryId = await Place(desk, entry, card.Email);

        var status = await desk.Edit(entryId, entry with
        {
            Date = WireFormat.Date(new DateOnly(2031, 8, 5)),
            StartTime = WireFormat.Time(new TimeOnly(16, 0)),
            EndTime = WireFormat.Time(new TimeOnly(17, 0))
        });

        var email = await _factory.Emails.WaitForDeliveryTo(card.Email);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(email.Subject, Is.EqualTo("Marush: Space of Care - termin je promenjen"));
            Assert.That(email.Content, Does.Contain($"{WireFormat.SerbianDate(new DateOnly(2031, 8, 4))} 11:00–12:00"));
            Assert.That(email.Content, Does.Contain($"{WireFormat.SerbianDate(new DateOnly(2031, 8, 5))} 16:00–17:00"));
        }
    }

    [Test]
    public async Task ShouldRaiseNoEventForANotesOnlyEdit()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(card), new DateOnly(2031, 8, 6), new TimeOnly(11, 0), new TimeOnly(12, 0));
        var entryId = await Place(desk, entry, card.Email);
        var eventsBefore = RescheduledEvents();

        var status = await desk.Edit(entryId, entry with { Notes = "Bring the voucher" });

        await WaitForTheEventQueueToDrain();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(RescheduledEvents(), Is.EqualTo(eventsBefore));
            Assert.That(_factory.Emails.DeliveredTo(card.Email), Is.Empty);
        }
    }

    private int RescheduledEvents() => _factory.PublishedEvents.All.OfType<AppointmentRescheduled>().Count();

    // A login is published through the same background queue, so once it shows up any reschedule event would have too.
    private async Task WaitForTheEventQueueToDrain()
    {
        var account = await StaffAccount.Register(_factory);
        using var marker = _factory.CreateApiClient();
        _ = await account.SignIn(marker);
        _ = await _factory.PublishedEvents.WaitFor<UserAuthenticated>(published => published.Details()[0] == account.Username);
    }

    private async Task<Guid> Place(SalonDesk desk, CalendarEntryBody entry, string email)
    {
        Assert.That(await desk.Place(entry), Is.EqualTo(HttpStatusCode.Created));
        var appointment = await _stored.SingleForEmail(email);
        return (await _stored.EntriesFor(appointment.Id)).Single().Id;
    }
}
