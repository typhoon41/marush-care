using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Calendar;

/// <summary>NewCalendarEntryDtoValidator: money limits and the admin time grid (POST api/calendar/entry).</summary>
public sealed class CalendarEntryValidationTests
{
    private readonly MarushApiFactory _factory = new();
    private const string SerbianMoneyMessage = "Iznos mora biti između 0 i 99.999.999,99 RSD.";

    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;

    public CalendarEntryValidationTests()
    {
        _stored = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule004_MoneyAboveTheMaximum_Returns400WithTheSerbianMessage()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, new CustomerCardBody()),
            new DateOnly(2031, 3, 3), new TimeOnly(12, 0), new TimeOnly(13, 0)) with { Money = 100_000_000.00m };

        using var response = await staff.Post("api/calendar/entry", entry);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await Errors(response, "money"), Is.EqualTo([SerbianMoneyMessage]));
    }

    // Observed: the message is formatted with the request culture, so an English request reads "99,999,999.99".
    [Test]
    public async Task Rule004_TheMoneyMessageNumberFollowsTheRequestCulture()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        using var english = await StaffAccount.SignedInClient(_factory, "en");
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, new CustomerCardBody()),
            new DateOnly(2031, 3, 4), new TimeOnly(12, 0), new TimeOnly(13, 0)) with { Money = -0.01m };

        using var response = await english.Post("api/calendar/entry", entry);

        Assert.That(await Errors(response, "money"), Is.EqualTo(["Iznos mora biti između 0 i 99,999,999.99 RSD."]));
    }

    [TestCase("12500.50", 12)]
    [TestCase("99999999.99", 13)]
    [TestCase("0", 14)]
    [TestCase(null, 15)]
    public async Task Rule004_MoneyInsideTheLimits_IsStoredAsSent(string? money, int hour)
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var card = new CustomerCardBody();
        var amount = money is null ? (decimal?)null : decimal.Parse(money, CultureInfo.InvariantCulture);
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, card),
            new DateOnly(2031, 3, 5), new TimeOnly(hour, 0), new TimeOnly(hour, 30)) with { Money = amount };

        using var response = await staff.Post("api/calendar/entry", entry);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((await _stored.SingleForEmail(card.Email)).Money, Is.EqualTo(amount));
    }

    // RULE-023 is marked wrong (Phase 5 blocks Sundays for admin entries); today a Sunday entry is accepted.
    [Test]
    public async Task Rule023_AnEntryOnASunday_IsAccepted()
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var sunday = new DateOnly(2031, 3, 9);
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, new CustomerCardBody()), sunday, new TimeOnly(12, 0), new TimeOnly(13, 0));

        using var response = await staff.Post("api/calendar/entry", entry);

        Assert.That(sunday.DayOfWeek, Is.EqualTo(DayOfWeek.Sunday));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [TestCase(18, 0, 22, 0, null, null)]
    [TestCase(17, 45, 22, 0, "endTime", "Termin ne može trajati duže od 4 sata.")]
    [TestCase(18, 0, 22, 15, "endTime", "Vreme kraja mora biti između 11:00 i 22:00.")]
    [TestCase(14, 10, 15, 10, "startTime", "Vreme početka mora biti na 15 minuta.")]
    [TestCase(10, 45, 11, 45, "startTime", "Vreme početka mora biti između 11:00 i 22:00.")]
    [TestCase(14, 0, 14, 0, "endTime", "Vreme kraja mora biti posle vremena početka.")]
    public async Task Rule023_AdminGrid_11To22_QuarterHours_AtMostFourHours(int startHour, int startMinute, int endHour, int endMinute,
        string? field, string? message)
    {
        using var staff = await StaffAccount.SignedInClient(_factory);
        var entry = CalendarEntryBody.ForCustomer(await _cards.Create(staff, new CustomerCardBody()), new DateOnly(2031, 3, 6),
            new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute));

        using var response = await staff.Post("api/calendar/entry", entry);

        if (field is null)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            return;
        }

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await Errors(response, field), Does.Contain(message));
    }

    private static async Task<IReadOnlyList<string?>> Errors(HttpResponseMessage response, string field)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return [.. body.GetProperty("errors").GetProperty(field).EnumerateArray().Select(error => error.GetString())];
    }
}
