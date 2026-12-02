using System.Net;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>CalendarRetrievalRepository.IsOccupied: which appointments block an admin entry, and that public booking is never checked.</summary>
public sealed class SlotConflictFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;
    private readonly SalonOwner _owner;

    public SlotConflictFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
        _owner = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldRejectAnOverlapAndAcceptBackToBackEntries()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var client = await desk.NewClient();

        var sequence = await PlaceInTurn(desk, client, new DateOnly(2031, 4, 2), (14, 15), (15, 16), (13, 14), (14.5, 15.5));

        var expected = new PlacementSequence([HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Conflict], 3);
        Assert.That(sequence, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldBeBlockedByARequestedRequestButNotByARejectedOne()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var client = await desk.NewClient();
        var day = BookingWindow.Weekday(7);
        _ = await _site.Request(OnlineBooking.On(day, SalonHours.Noon));
        await _owner.Reject(await _site.Request(OnlineBooking.On(day, new TimeOnly(16, 0))));

        var sequence = await PlaceInTurn(desk, client, day, (12.5, 13), (16, 17));

        Assert.That(sequence, Is.EqualTo(new PlacementSequence([HttpStatusCode.Conflict, HttpStatusCode.Created], 1)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldNeverCheckThePublicBookingSlot()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(8);
        _ = await desk.ScheduleNewClient(new CustomerCardBody(), day, new TimeOnly(14, 0), new TimeOnly(15, 0));
        var first = await _site.Request(OnlineBooking.On(day, new TimeOnly(14, 0)));

        var second = await _site.Request(OnlineBooking.On(day, new TimeOnly(14, 0)));

        Assert.That(second, Is.Not.EqualTo(first));
    }

    [Test]
    public async Task ShouldCountAnEntryWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = new DateOnly(2031, 4, 9);
        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), day, new TimeOnly(14, 0), new TimeOnly(14, 15));
        await ClearEndTime(visit.AppointmentId);

        var sequence = await PlaceInTurn(desk, visit.ClientId, day, (14.5, 15), (15, 15.5));

        Assert.That(sequence, Is.EqualTo(new PlacementSequence([HttpStatusCode.Conflict, HttpStatusCode.Created], 2)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldShowAnEntryWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = new DateOnly(2031, 4, 10);
        var visit = await desk.ScheduleNewClient(new CustomerCardBody(), day, new TimeOnly(14, 0), new TimeOnly(14, 15));
        await ClearEndTime(visit.AppointmentId);

        var week = await CalendarWeekView.Load(desk.Staff, day);

        Assert.That(week.EntryTimes(visit.AppointmentId), Is.EqualTo(new SlotTimes("14:00:00", "15:00:00")).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldShowARequestWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(9);
        var request = await _site.Request(OnlineBooking.On(day, new TimeOnly(18, 30)));
        await ClearEndTime(request);

        var week = await CalendarWeekView.Load(desk.Staff, day);

        Assert.That(week.RequestTimes(request), Is.EqualTo(new SlotTimes("18:30:00", "19:30:00")).UsingPropertiesComparer());
    }

    // Each slot is (start, end) in hours; a half hour is .5.
    private async Task<PlacementSequence> PlaceInTurn(SalonDesk desk, Guid client, DateOnly day, params (double Start, double End)[] slots)
    {
        var answers = new List<HttpStatusCode>();
        foreach (var (start, end) in slots)
        {
            answers.Add(await desk.Place(CalendarEntryBody.ForCustomer(client, day, SalonHours.At(start), SalonHours.At(end))));
        }

        return new PlacementSequence(answers, (await _stored.ForCustomer(client)).Count);
    }

    // ExpectedEndTime is nullable, but every API path fills it, so the row is edited directly.
    private async Task ClearEndTime(Guid appointmentId) =>
        await _factory.ChangeDatabase(async context =>
            (await context.Set<AppointmentDto>().SingleAsync(appointment => appointment.Id == appointmentId, TestContext.CurrentContext.CancellationToken))
                .ExpectedEndTime = null);
}
