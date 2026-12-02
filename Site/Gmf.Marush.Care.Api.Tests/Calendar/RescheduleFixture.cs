using System.Net;
using Gmf.Marush.Care.Domain.Events.Calendar;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>PUT api/calendar/entry/{id}: a moved entry tells the client after the commit (CalendarService.UpdateEntry, AppointmentRescheduledHandler).</summary>
public sealed class RescheduleFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly BackgroundEvents _events;

    public RescheduleFixture() => _events = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldEmailTheClientTheOldAndNewTimeInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var visit = await desk.ScheduleNewClient(card, new DateOnly(2031, 8, 4), SalonHours.Eleven, SalonHours.Noon);
        var moved = visit.Entry with { Date = WireFormat.Date(new DateOnly(2031, 8, 5)), StartTime = WireFormat.Time(new TimeOnly(16, 0)), EndTime = WireFormat.Time(new TimeOnly(17, 0)) };

        var outcome = await Edit(desk, visit.EntryId, moved, card.Email, $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 4))} 11:00–12:00",
            $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 5))} 16:00–17:00");

        Assert.That(outcome, Is.EqualTo(new RescheduleOutcome(HttpStatusCode.NoContent, 1, [EmailSubject.SerbianReschedule], true)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRaiseNoEventForANotesOnlyEdit()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var visit = await desk.ScheduleNewClient(card, new DateOnly(2031, 8, 6), SalonHours.Eleven, SalonHours.Noon);

        var outcome = await Edit(desk, visit.EntryId, visit.Entry with { Notes = "Bring the voucher" }, card.Email);

        Assert.That(outcome, Is.EqualTo(RescheduleOutcome.Unannounced()).UsingPropertiesComparer());
    }

    // Times to find in the client's email; without them only the event and email counts are taken.
    private async Task<RescheduleOutcome> Edit(SalonDesk desk, Guid entryId, CalendarEntryBody entry, string email, params string[] times)
    {
        var eventsBefore = _factory.PublishedEvents.Count<AppointmentRescheduled>();

        var status = await desk.Edit(entryId, entry);

        if (times.Length > 0)
        {
            _ = await _factory.Emails.WaitForDeliveryTo(email);
        }

        await _events.Drain();
        var emails = _factory.Emails.DeliveredTo(email);
        bool? showsTimes = times.Length == 0 ? null : emails.Any(sent => times.All(time => sent.Content.Contains(time, StringComparison.Ordinal)));
        return new RescheduleOutcome(status, _factory.PublishedEvents.Count<AppointmentRescheduled>() - eventsBefore, [.. emails.Select(sent => sent.Subject)], showsTimes);
    }
}
