using System.Net;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>CalendarRetrievalRepository.IsOccupied: which appointments block an admin entry, and that public booking is never checked.</summary>
public sealed class SlotConflictFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public SlotConflictFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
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
        _ = await RequestOnline(day, new TimeOnly(12, 0));
        await Reject(await RequestOnline(day, new TimeOnly(16, 0)));

        var sequence = await PlaceInTurn(desk, client, day, (12.5, 13), (16, 17));

        Assert.That(sequence, Is.EqualTo(new PlacementSequence([HttpStatusCode.Conflict, HttpStatusCode.Created], 1)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldNeverCheckThePublicBookingSlot()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(8);
        await desk.Schedule(CalendarEntryBody.ForCustomer(await desk.NewClient(), day, new TimeOnly(14, 0), new TimeOnly(15, 0)));
        var first = await RequestOnline(day, new TimeOnly(14, 0));

        var second = await RequestOnline(day, new TimeOnly(14, 0));

        Assert.That(second, Is.Not.EqualTo(first));
    }

    [Test]
    public async Task ShouldCountAnEntryWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var client = await desk.NewClient(card);
        var day = new DateOnly(2031, 4, 9);
        await desk.Schedule(CalendarEntryBody.ForCustomer(client, day, new TimeOnly(14, 0), new TimeOnly(14, 15)));
        await ClearEndTime((await _stored.SingleForEmail(card.Email)).Id);

        var sequence = await PlaceInTurn(desk, client, day, (14.5, 15), (15, 15.5));

        Assert.That(sequence, Is.EqualTo(new PlacementSequence([HttpStatusCode.Conflict, HttpStatusCode.Created], 2)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldShowAnEntryWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var day = new DateOnly(2031, 4, 10);
        await desk.Schedule(CalendarEntryBody.ForCustomer(await desk.NewClient(card), day, new TimeOnly(14, 0), new TimeOnly(14, 15)));
        var appointment = (await _stored.SingleForEmail(card.Email)).Id;
        await ClearEndTime(appointment);

        var week = await CalendarWeekView.Load(desk.Staff, day);

        Assert.That(week.EntryTimes(appointment), Is.EqualTo(new SlotTimes("14:00:00", "15:00:00")).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldShowARequestWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(9);
        var request = await RequestOnline(day, new TimeOnly(18, 30));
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
            answers.Add(await desk.Place(CalendarEntryBody.ForCustomer(client, day, AtHour(start), AtHour(end))));
        }

        return new PlacementSequence(answers, (await _stored.ForCustomer(client)).Count);
    }

    private static TimeOnly AtHour(double hour) => TimeOnly.FromTimeSpan(TimeSpan.FromHours(hour));

    private async Task<Guid> RequestOnline(DateOnly day, TimeOnly time) => await _site.Request(OnlineBooking.On(day, time));

    private async Task Reject(Guid appointmentId)
    {
        using var owner = _factory.CreateApiClient();
        using var decision = await owner.Get($"api/appointment/decision?appointmentId={appointmentId}&accepted=false&date=x");
    }

    // ExpectedEndTime is nullable, but every API path fills it, so the row is edited directly.
    private async Task ClearEndTime(Guid appointmentId) =>
        await _factory.ChangeDatabase(async context =>
            (await context.Set<AppointmentDto>().SingleAsync(appointment => appointment.Id == appointmentId, TestContext.CurrentContext.CancellationToken))
                .ExpectedEndTime = null);
}
