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
    public async Task EmailOldAndNewTimeInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var visit = await desk.ScheduleNewClient(card, new DateOnly(2031, 8, 4), SalonHours.Eleven, SalonHours.Noon);
        var moved = visit.Entry with { Date = WireFormat.Date(new DateOnly(2031, 8, 5)), StartTime = WireFormat.Time(new TimeOnly(16, 0)), EndTime = WireFormat.Time(new TimeOnly(17, 0)) };

        var outcome = await Edit(desk, visit.EntryId, moved, card.Email, $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 4))} 11:00–12:00",
            $"{WireFormat.SerbianDate(new DateOnly(2031, 8, 5))} 16:00–17:00");

        outcome.ShouldEqual(new RescheduleOutcome(HttpStatusCode.NoContent, 1, [EmailSubject.SerbianReschedule], true));
    }

    [Test]
    public async Task PublishNoEventForNotesOnlyEdit()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var visit = await desk.ScheduleNewClient(card, new DateOnly(2031, 8, 6), SalonHours.Eleven, SalonHours.Noon);

        var outcome = await Edit(desk, visit.EntryId, visit.Entry with { Notes = "Bring the voucher" }, card.Email);

        outcome.ShouldEqual(RescheduleOutcome.Unannounced());
    }

    [Test]
    public async Task AnnounceNothingForClientWithoutEmail()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = new DateOnly(2031, 8, 7);
        var newClient = NewClientBody.For(ClientName.Lana);
        var entry = CalendarEntryBody.ForNewClient(newClient, day, SalonHours.Eleven, SalonHours.Noon);
        await desk.Schedule(entry);
        var client = (await new ClientCards(_factory).AllIdsForPhone(newClient.Phone)).Single();
        var stored = await new StoredAppointments(_factory).SingleEntryForCustomer(client);
        var eventsBefore = _factory.PublishedEvents.Count<AppointmentRescheduled>();

        var status = await desk.Edit(stored.Id, entry with { NewClient = null, AppointmentId = stored.AppointmentId, StartTime = WireFormat.Time(new TimeOnly(16, 0)), EndTime = WireFormat.Time(new TimeOnly(17, 0)) });

        await _events.Drain();
        var listed = (await CalendarWeekView.Load(desk.Staff, day)).Entries
            .Single(item => item.GetProperty("id").GetGuid() == stored.Id).GetProperty("clientHasEmail").GetBoolean();
        var move = new RescheduleOutcome(status, _factory.PublishedEvents.Count<AppointmentRescheduled>() - eventsBefore, [], null);
        new UnreachableClientMove(listed, move).ShouldEqual(new UnreachableClientMove(false, RescheduleOutcome.Unannounced()));
    }

    private async Task<RescheduleOutcome> Edit(SalonDesk desk, Guid entryId, CalendarEntryBody entry, string email, params string[] timesInEmail)
    {
        var eventsBefore = _factory.PublishedEvents.Count<AppointmentRescheduled>();

        var status = await desk.Edit(entryId, entry);

        if (timesInEmail.Length > 0)
        {
            _ = await _factory.Emails.WaitForDeliveryTo(email);
        }

        await _events.Drain();
        var emails = _factory.Emails.DeliveredTo(email);
        bool? showsTimes = timesInEmail.Length == 0 ? null : emails.Any(sent => timesInEmail.All(time => sent.Content.Contains(time, StringComparison.Ordinal)));
        return new RescheduleOutcome(status, _factory.PublishedEvents.Count<AppointmentRescheduled>() - eventsBefore, [.. emails.Select(sent => sent.Subject)], showsTimes);
    }
}
