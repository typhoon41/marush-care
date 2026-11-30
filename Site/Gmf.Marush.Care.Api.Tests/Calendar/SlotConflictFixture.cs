using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;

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
        var day = new DateOnly(2031, 4, 2);

        HttpStatusCode[] placed =
        [
            await Place(desk, client, day, new TimeOnly(14, 0), new TimeOnly(15, 0)),
            await Place(desk, client, day, new TimeOnly(15, 0), new TimeOnly(16, 0)),
            await Place(desk, client, day, new TimeOnly(13, 0), new TimeOnly(14, 0)),
            await Place(desk, client, day, new TimeOnly(14, 30), new TimeOnly(15, 30))
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(placed, Is.EqualTo([HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Conflict]));
            Assert.That(await _stored.ForCustomer(client), Has.Count.EqualTo(3));
        }
    }

    [Test]
    public async Task ShouldBeBlockedByARequestedRequestButNotByARejectedOne()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var client = await desk.NewClient();
        var day = BookingWindow.Weekday(7);
        var requested = await RequestOnline(day, new TimeOnly(12, 0));
        await Reject(await RequestOnline(day, new TimeOnly(16, 0)));

        HttpStatusCode[] placed =
        [
            await Place(desk, client, day, new TimeOnly(12, 30), new TimeOnly(13, 0)),
            await Place(desk, client, day, new TimeOnly(16, 0), new TimeOnly(17, 0))
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(placed, Is.EqualTo([HttpStatusCode.Conflict, HttpStatusCode.Created]));
            Assert.That(requested, Is.Not.EqualTo(Guid.Empty));
        }
    }

    [Test]
    public async Task ShouldNeverCheckThePublicBookingSlot()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(8);
        Assert.That(await Place(desk, await desk.NewClient(), day, new TimeOnly(14, 0), new TimeOnly(15, 0)), Is.EqualTo(HttpStatusCode.Created));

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
        Assert.That(await Place(desk, client, day, new TimeOnly(14, 0), new TimeOnly(14, 15)), Is.EqualTo(HttpStatusCode.Created));
        var appointmentId = (await _stored.SingleForEmail(card.Email)).Id;
        await ClearEndTime(appointmentId);

        HttpStatusCode[] placed =
        [
            await Place(desk, client, day, new TimeOnly(14, 30), new TimeOnly(15, 0)),
            await Place(desk, client, day, new TimeOnly(15, 0), new TimeOnly(15, 30))
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(placed, Is.EqualTo([HttpStatusCode.Conflict, HttpStatusCode.Created]));
            Assert.That((await CalendarWeekView.Load(desk.Staff, day)).EntryTimes(appointmentId), Is.EqualTo(("14:00:00", "15:00:00")));
        }
    }

    [Test]
    public async Task ShouldShowARequestWithoutEndAsOneHour()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var day = BookingWindow.Weekday(9);
        var request = await RequestOnline(day, new TimeOnly(18, 30));
        await ClearEndTime(request);

        var week = await CalendarWeekView.Load(desk.Staff, day);

        Assert.That(week.RequestTimes(request), Is.EqualTo(("18:30:00", "19:30:00")));
    }

    private static async Task<HttpStatusCode> Place(SalonDesk desk, Guid client, DateOnly day, TimeOnly start, TimeOnly end) =>
        await desk.Place(CalendarEntryBody.ForCustomer(client, day, start, end));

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
