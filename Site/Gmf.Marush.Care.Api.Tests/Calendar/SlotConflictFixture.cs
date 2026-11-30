using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>CalendarRetrievalRepository.IsOccupied: which appointments block an admin entry, and that public booking is never checked.</summary>
public sealed class SlotConflictTests
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;

    public SlotConflictTests()
    {
        _stored = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule033_OverlapReturns409_BackToBackIsAccepted()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var client = await _cards.Create(staff, new CustomerCardBody());
        var day = new DateOnly(2031, 4, 2);

        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 0), new TimeOnly(15, 0))), Is.EqualTo(HttpStatusCode.Created));
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(15, 0), new TimeOnly(16, 0))), Is.EqualTo(HttpStatusCode.Created));
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(13, 0), new TimeOnly(14, 0))), Is.EqualTo(HttpStatusCode.Created));
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 30), new TimeOnly(15, 30))), Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await _stored.ForCustomer(client)).Count, Is.EqualTo(3));
    }

    [Test]
    public async Task Rule033_ARequestedOnlineRequestBlocks_ARejectedOneDoesNot()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var client = await _cards.Create(staff, new CustomerCardBody());
        var day = BookingWindow.Weekday(7);
        var requested = await RequestOnline(day, new TimeOnly(12, 0));
        var rejected = await RequestOnline(day, new TimeOnly(16, 0));
        using var owner = _factory.CreateApiClient();
        using var decision = await owner.Get($"api/appointment/decision?appointmentId={rejected}&accepted=false&date=x");

        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(12, 30), new TimeOnly(13, 0))), Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(16, 0), new TimeOnly(17, 0))), Is.EqualTo(HttpStatusCode.Created));
        Assert.That(requested, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task Rule033_PublicBookingNeverChecksTheSlot()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var client = await _cards.Create(staff, new CustomerCardBody());
        var day = BookingWindow.Weekday(8);
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 0), new TimeOnly(15, 0))), Is.EqualTo(HttpStatusCode.Created));

        var first = await RequestOnline(day, new TimeOnly(14, 0));
        var second = await RequestOnline(day, new TimeOnly(14, 0));

        Assert.That(second, Is.Not.EqualTo(first));
    }

    [Test]
    public async Task Rule005_AnEntryWithoutAnEndTimeCountsAsOneHour()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var card = new CustomerCardBody();
        var client = await _cards.Create(staff, card);
        var day = new DateOnly(2031, 4, 9);
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 0), new TimeOnly(14, 15))), Is.EqualTo(HttpStatusCode.Created));
        var appointmentId = (await _stored.SingleForEmail(card.Email)).Id;
        await ClearEndTime(appointmentId);

        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 30), new TimeOnly(15, 0))), Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await Place(staff, CalendarEntryBody.ForCustomer(client, day, new TimeOnly(15, 0), new TimeOnly(15, 30))), Is.EqualTo(HttpStatusCode.Created));
        var week = await CalendarWeekView.Load(staff, day);
        Assert.That(week.EntryTimes(appointmentId), Is.EqualTo(("14:00:00", "15:00:00")));
    }

    [Test]
    public async Task Rule005_AnOnlineRequestWithoutAnEndTimeIsShownAsOneHour()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var day = BookingWindow.Weekday(9);
        var request = await RequestOnline(day, new TimeOnly(18, 30));
        await ClearEndTime(request);

        var week = await CalendarWeekView.Load(staff, day);

        Assert.That(week.RequestTimes(request), Is.EqualTo(("18:30:00", "19:30:00")));
    }

    private static async Task<HttpStatusCode> Place(MarushApiClient staff, CalendarEntryBody entry)
    {
        using var response = await staff.Post("api/calendar/entry", entry);
        return response.StatusCode;
    }

    private async Task<Guid> RequestOnline(DateOnly day, TimeOnly time)
    {
        var booking = OnlineBooking.On(day, time);
        using var visitor = _factory.CreateApiClient();
        using var response = await visitor.Post("api/appointment", booking);
        _ = response.EnsureSuccessStatusCode();
        return (await _stored.SingleForEmail(booking.Email)).Id;
    }

    // ExpectedEndTime is nullable, but every API path fills it, so the row is edited directly.
    private async Task ClearEndTime(Guid appointmentId) =>
        await _factory.ChangeDatabase(async context =>
            (await context.Set<AppointmentDto>().SingleAsync(appointment => appointment.Id == appointmentId, TestContext.CurrentContext.CancellationToken))
                .ExpectedEndTime = null);
}
