using System.Net;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Api.Tests.Calendar.Sources;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>NewCalendarEntryDtoValidator: money limits and the admin time grid (POST api/calendar/entry).</summary>
public sealed class CalendarEntryValidationFixture
{
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly TimeOnly OneHourAfterNoon = new(13, 0);

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;

    public CalendarEntryValidationFixture() => _stored = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldRejectMoneyAboveTheMaximumInSerbian()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var entry = await AtNoon(desk, new DateOnly(2031, 3, 3)) with { Money = 100_000_000.00m };

        var answer = await Validate(desk.Staff, entry, "money");

        Assert.That(answer, Is.EqualTo(ValidationAnswer.Rejected("Iznos mora biti između 0 i 99.999.999,99 RSD.")).UsingPropertiesComparer());
    }

    // The message is formatted with the request culture, so an English request reads "99,999,999.99".
    [Test]
    public async Task ShouldFormatTheMoneyMessageInTheRequestCulture()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        using var english = await StaffAccount.SignedInClient(_factory, "en");
        var entry = await AtNoon(desk, new DateOnly(2031, 3, 4)) with { Money = -0.01m };

        var answer = await Validate(english, entry, "money");

        Assert.That(answer, Is.EqualTo(ValidationAnswer.Rejected("Iznos mora biti između 0 i 99,999,999.99 RSD.")).UsingPropertiesComparer());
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
        Assert.That(placed, Is.EqualTo(new PlacedMoney(HttpStatusCode.Created, amount.Money)).UsingPropertiesComparer());
    }

    // Blocking Sundays is reviewed as wrong (Phase 5 blocks Sundays for admin entries); today a Sunday entry is accepted.
    [Test]
    public async Task ShouldAcceptASunday()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var client = await desk.NewClient(card);
        var sunday = new DateOnly(2031, 3, 9);

        var placed = await Place(desk, CalendarEntryBody.ForCustomer(client, sunday, Noon, OneHourAfterNoon), card.Email);

        var expected = PlacedAppointment.OnCalendar(AppointmentStatus.Approved.Value, client, card.Phones[0], sunday, Noon, OneHourAfterNoon);
        Assert.That(placed, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldAcceptFourHoursEndingAtTen()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Place(OnTheGrid(await desk.NewClient(), new TimeOnly(18, 0), new TimeOnly(22, 0)));

        Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
    }

    [TestCaseSource(typeof(OffGridTimeSource), nameof(OffGridTimeSource.Cases))]
    public async Task ShouldRejectTimesOffTheGrid(OffGridTimeData time)
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var entry = OnTheGrid(await desk.NewClient(), time.Start, time.End);

        var answer = await Validate(desk.Staff, entry, time.Field);

        Assert.That(answer, Is.EqualTo(ValidationAnswer.Rejected(time.Messages)).UsingPropertiesComparer());
    }

    private static async Task<CalendarEntryBody> AtNoon(SalonDesk desk, DateOnly day) =>
        CalendarEntryBody.ForCustomer(await desk.NewClient(), day, Noon, OneHourAfterNoon);

    private static CalendarEntryBody OnTheGrid(Guid client, TimeOnly start, TimeOnly end) =>
        CalendarEntryBody.ForCustomer(client, new DateOnly(2031, 3, 6), start, end);

    private static async Task<ValidationAnswer> Validate(MarushApiClient staff, CalendarEntryBody entry, string field)
    {
        using var response = await staff.Post("api/calendar/entry", entry);
        return await ValidationAnswer.Read(response, field);
    }

    private async Task<PlacedAppointment> Place(SalonDesk desk, CalendarEntryBody entry, string email)
    {
        var status = await desk.Place(entry);
        var appointment = await _stored.SingleForEmail(email);
        return PlacedAppointment.From(status, appointment, (await _stored.EntriesFor(appointment.Id)).Count);
    }
}
