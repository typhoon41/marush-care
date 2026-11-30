using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>NewCalendarEntryDtoValidator: money limits and the admin time grid (POST api/calendar/entry).</summary>
public sealed class CalendarEntryValidationFixture
{
    private const string SerbianMoneyMessage = "Iznos mora biti između 0 i 99.999.999,99 RSD.";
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
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(), new DateOnly(2031, 3, 3), Noon, OneHourAfterNoon) with { Money = 100_000_000.00m };

        using var response = await desk.Staff.Post("api/calendar/entry", entry);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await Errors(response, "money"), Is.EqualTo([SerbianMoneyMessage]));
        }
    }

    // The message is formatted with the request culture, so an English request reads "99,999,999.99".
    [Test]
    public async Task ShouldFormatTheMoneyMessageInTheRequestCulture()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        using var english = await StaffAccount.SignedInClient(_factory, "en");
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(), new DateOnly(2031, 3, 4), Noon, OneHourAfterNoon) with { Money = -0.01m };

        using var response = await english.Post("api/calendar/entry", entry);

        Assert.That(await Errors(response, "money"), Is.EqualTo(["Iznos mora biti između 0 i 99,999,999.99 RSD."]));
    }

    [TestCase("12500.50", 12)]
    [TestCase("99999999.99", 13)]
    [TestCase("0", 14)]
    [TestCase(null, 15)]
    public async Task ShouldStoreMoneyInsideTheLimitsAsSent(string? money, int hour)
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody();
        var amount = money is null ? (decimal?)null : decimal.Parse(money, CultureInfo.InvariantCulture);
        var entry = CalendarEntryBody.ForCustomer(await desk.NewClient(card), new DateOnly(2031, 3, 5), new TimeOnly(hour, 0), new TimeOnly(hour, 30)) with { Money = amount };

        var status = await desk.Place(entry);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
            Assert.That((await _stored.SingleForEmail(card.Email)).Money, Is.EqualTo(amount));
        }
    }

    // Blocking Sundays is reviewed as wrong (Phase 5 blocks Sundays for admin entries); today a Sunday entry is accepted.
    [Test]
    public async Task ShouldAcceptASunday()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var sunday = new DateOnly(2031, 3, 9);

        var status = await desk.Place(CalendarEntryBody.ForCustomer(await desk.NewClient(), sunday, Noon, OneHourAfterNoon));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sunday.DayOfWeek, Is.EqualTo(DayOfWeek.Sunday));
            Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
        }
    }

    [Test]
    public async Task ShouldAcceptFourHoursEndingAtTen()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.Place(OnTheGrid(await desk.NewClient(), new TimeOnly(18, 0), new TimeOnly(22, 0)));

        Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
    }

    [TestCase(17, 45, 22, 0, "endTime", "Termin ne može trajati duže od 4 sata.")]
    [TestCase(18, 0, 22, 15, "endTime", "Vreme kraja mora biti između 11:00 i 22:00.")]
    [TestCase(14, 10, 15, 10, "startTime", "Vreme početka mora biti na 15 minuta.")]
    [TestCase(10, 45, 11, 45, "startTime", "Vreme početka mora biti između 11:00 i 22:00.")]
    [TestCase(14, 0, 14, 0, "endTime", "Vreme kraja mora biti posle vremena početka.")]
    public async Task ShouldRejectTimesOffTheGrid(int startHour, int startMinute, int endHour, int endMinute, string field, string message)
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var entry = OnTheGrid(await desk.NewClient(), new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));

        using var response = await desk.Staff.Post("api/calendar/entry", entry);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await Errors(response, field), Does.Contain(message));
        }
    }

    private static CalendarEntryBody OnTheGrid(Guid client, TimeOnly start, TimeOnly end) =>
        CalendarEntryBody.ForCustomer(client, new DateOnly(2031, 3, 6), start, end);

    private static async Task<IReadOnlyList<string?>> Errors(HttpResponseMessage response, string field)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return [.. body.GetProperty("errors").GetProperty(field).EnumerateArray().Select(error => error.GetString())];
    }
}
