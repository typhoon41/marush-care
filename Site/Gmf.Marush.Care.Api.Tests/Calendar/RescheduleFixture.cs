using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Events.Calendar;
using Gmf.Marush.Care.Domain.Events.User;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>PUT api/calendar/entry/{id}: a moved entry tells the client after the commit (CalendarService.UpdateEntry, AppointmentRescheduledHandler).</summary>
public sealed class RescheduleTests
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;

    public RescheduleTests()
    {
        _stored = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule052_Rule053_MovingAnEntry_EmailsTheClientTheOldAndNewTimeInSerbian()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, card), new DateOnly(2031, 8, 4), new TimeOnly(11, 0), new TimeOnly(12, 0));
        var entryId = await Place(staff, entry, card.Email);

        using var moved = await staff.Put($"api/calendar/entry/{entryId}", entry with
        {
            Date = WireFormat.Date(new DateOnly(2031, 8, 5)),
            StartTime = WireFormat.Time(new TimeOnly(16, 0)),
            EndTime = WireFormat.Time(new TimeOnly(17, 0))
        });

        Assert.That(moved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var email = await _factory.Emails.WaitForDeliveryTo(card.Email);
        Assert.That(email.Subject, Is.EqualTo("Marush: Space of Care - termin je promenjen"));
        Assert.That(email.Content, Does.Contain($"{WireFormat.SerbianDate(new DateOnly(2031, 8, 4))} 11:00–12:00"));
        Assert.That(email.Content, Does.Contain($"{WireFormat.SerbianDate(new DateOnly(2031, 8, 5))} 16:00–17:00"));
    }

    [Test]
    public async Task Rule052_ANotesOnlyEdit_RaisesNoRescheduledEvent()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, card), new DateOnly(2031, 8, 6), new TimeOnly(11, 0), new TimeOnly(12, 0));
        var entryId = await Place(staff, entry, card.Email);
        var eventsBefore = _factory.PublishedEvents.All.OfType<AppointmentRescheduled>().Count();

        using var edited = await staff.Put($"api/calendar/entry/{entryId}", entry with { Notes = "Bring the voucher" });
        // A login is published through the same background queue, so once it shows up any reschedule event would have too.
        var account = await StaffAccount.Register(_factory);
        using var marker = _factory.CreateApiClient();
        _ = await account.SignIn(marker);
        _ = await _factory.PublishedEvents.WaitFor<UserAuthenticated>(published => published.Details()[0] == account.Username);

        Assert.That(edited.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(_factory.PublishedEvents.All.OfType<AppointmentRescheduled>().Count(), Is.EqualTo(eventsBefore));
        Assert.That(_factory.Emails.DeliveredTo(card.Email), Is.Empty);
    }

    private async Task<Guid> Place(MarushApiClient staff, CalendarEntryBody entry, string email)
    {
        using var response = await staff.Post("api/calendar/entry", entry);
        _ = response.EnsureSuccessStatusCode();
        var appointment = await _stored.SingleForEmail(email);
        return (await _stored.EntriesFor(appointment.Id)).Single().Id;
    }
}
