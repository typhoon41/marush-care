using System.Net;
using Gmf.Marush.Care.Domain.Events.Calendar;
using Gmf.Marush.Care.Domain.Events.User;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>PUT api/calendar/entry/{id}: a moved entry tells the client after the commit (CalendarService.UpdateEntry, AppointmentRescheduledHandler).</summary>
public sealed class RescheduleFixture
{
    private const string SerbianRescheduleSubject = "Marush: Space of Care - termin je promenjen";

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;

    public RescheduleFixture() => _stored = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldEmailTheClientTheOldAndNewTimeInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var (entry, entryId, email) = await Scheduled(desk, new DateOnly(2031, 8, 4));
        var moved = entry with { Date = WireFormat.Date(new DateOnly(2031, 8, 5)), StartTime = WireFormat.Time(new TimeOnly(16, 0)), EndTime = WireFormat.Time(new TimeOnly(17, 0)) };

        var outcome = await Edit(desk, entryId, moved, email, $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 4))} 11:00–12:00",
            $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 5))} 16:00–17:00");

        Assert.That(outcome, Is.EqualTo(new RescheduleOutcome(HttpStatusCode.NoContent, 1, [SerbianRescheduleSubject], true)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRaiseNoEventForANotesOnlyEdit()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var (entry, entryId, email) = await Scheduled(desk, new DateOnly(2031, 8, 6));

        var outcome = await Edit(desk, entryId, entry with { Notes = "Bring the voucher" }, email);

        Assert.That(outcome, Is.EqualTo(RescheduleOutcome.Unannounced()).UsingPropertiesComparer());
    }

    private async Task<(CalendarEntryBody Entry, Guid EntryId, string Email)> Scheduled(SalonDesk desk, DateOnly day)
    {
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(card), day, new TimeOnly(11, 0), new TimeOnly(12, 0));
        await desk.Schedule(entry);
        var appointment = await _stored.SingleForEmail(card.Email);
        return (entry, (await _stored.EntriesFor(appointment.Id)).Single().Id, card.Email);
    }

    // Times to find in the client's email; without them only the event and email counts are taken.
    private async Task<RescheduleOutcome> Edit(SalonDesk desk, Guid entryId, CalendarEntryBody entry, string email, params string[] times)
    {
        var eventsBefore = RescheduledEvents();

        var status = await desk.Edit(entryId, entry);

        if (times.Length > 0)
        {
            _ = await _factory.Emails.WaitForDeliveryTo(email);
        }

        await WaitForTheEventQueueToDrain();
        var emails = _factory.Emails.DeliveredTo(email);
        bool? showsTimes = times.Length == 0 ? null : emails.Any(sent => times.All(time => sent.Content.Contains(time, StringComparison.Ordinal)));
        return new RescheduleOutcome(status, RescheduledEvents() - eventsBefore, [.. emails.Select(sent => sent.Subject)], showsTimes);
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
}
