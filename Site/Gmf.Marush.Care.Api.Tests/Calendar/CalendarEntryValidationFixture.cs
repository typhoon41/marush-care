using System.Net;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>NewCalendarEntryDtoValidator: money limits and the admin time grid (POST api/calendar/entry).</summary>
public sealed class CalendarEntryValidationFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;

    public CalendarEntryValidationFixture() => _stored = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldRejectMoneyAboveTheMaximumInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var entry = await AtNoon(desk, new DateOnly(2031, 3, 3)) with { Money = MoneyLimit.EntryAboveMaximum };

        var answer = await desk.Validate(entry, "money");

        answer.ShouldEqual(ValidationAnswer.Rejected("Iznos mora biti između 0 i 99.999.999,99 RSD."));
    }

    // The message is formatted with the request culture, so an English request reads "99,999,999.99".
    [Test]
    public async Task ShouldFormatTheMoneyMessageInTheRequestCulture()
    {
        using var desk = await SalonDesk.SignIn(_factory, Language.English);
        var entry = await AtNoon(desk, new DateOnly(2031, 3, 4)) with { Money = MoneyLimit.EntryBelowMinimum };

        var answer = await desk.Validate(entry, "money");

        answer.ShouldEqual(ValidationAnswer.Rejected("Iznos mora biti između 0 i 99,999,999.99 RSD."));
    }

    [TestCaseSource(typeof(StoredMoneySource), nameof(StoredMoneySource.Cases))]
    public async Task ShouldStoreMoneyInsideTheLimitsAsSent(StoredMoneyData amount)
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(card), new DateOnly(2031, 3, 5), amount.Start, amount.Start.AddMinutes(30)) with
        {
            Money = amount.Money
        };

        var status = await desk.Place(entry);

        var placed = new PlacedMoney(status, (await _stored.SingleForEmail(card.Email)).Money);
        placed.ShouldEqual(new PlacedMoney(HttpStatusCode.Created, amount.Money));
    }

    // Blocking Sundays is reviewed as wrong (Phase 5 blocks Sundays for admin entries); today a Sunday entry is accepted.
    [Test]
    public async Task ShouldAcceptASunday()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var client = await desk.NewClient(card);
        var sunday = new DateOnly(2031, 3, 9);

        var status = await desk.Place(CalendarEntryBody.ForCustomer(client, sunday, SalonHours.Noon, SalonHours.OneHourAfterNoon));

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Approved.Value, client, card.Phones[0], sunday, SalonHours.Noon, SalonHours.OneHourAfterNoon);
        var placed = await _stored.Placement(status, await _stored.SingleForEmail(card.Email));
        placed.ShouldEqual(expected);
    }

    [Test]
    public async Task ShouldAcceptFourHoursEndingAtTen()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Place(OnTheGrid(await desk.NewClient(), new TimeOnly(18, 0), new TimeOnly(22, 0)));

        status.ShouldEqual(HttpStatusCode.Created);
    }

    [TestCaseSource(typeof(OffGridTimeSource), nameof(OffGridTimeSource.Cases))]
    public async Task ShouldRejectTimesOffTheGrid(OffGridTimeData time)
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var entry = OnTheGrid(await desk.NewClient(), time.Start, time.End);

        var answer = await desk.Validate(entry, time.Field);

        answer.ShouldEqual(ValidationAnswer.Rejected(time.Messages));
    }

    private static async Task<CalendarEntryBody> AtNoon(SalonDesk desk, DateOnly day) =>
        CalendarEntryBody.ForCustomer(await desk.NewClient(), day, SalonHours.Noon, SalonHours.OneHourAfterNoon);

    private static CalendarEntryBody OnTheGrid(Guid client, TimeOnly start, TimeOnly end) =>
        CalendarEntryBody.ForCustomer(client, new DateOnly(2031, 3, 6), start, end);
}
