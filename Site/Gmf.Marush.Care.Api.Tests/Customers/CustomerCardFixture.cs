using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Api.Tests.Customers;

/// <summary>The client card (api/customer): which visits it shows and what saving it does (CustomerModificationRepository.SetAppointmentsFor).</summary>
public sealed class CustomerCardFixture
{
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public CustomerCardFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldAddPerformedVisitsKeepListedOnesAndDeleteTheRest()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0653334444"] };
        var calendarVisit = new DateOnly(2031, 6, 10);
        var client = await ClientWithAVisitAndARequest(desk, card, calendarVisit, BookingWindow.Weekday(10));
        Assert.That(await _stored.ForCustomer(client), Has.Count.EqualTo(2));
        var historyVisit = new DateOnly(2026, 11, 1);

        var status = await Save(desk, card with { Id = client, Appointments = [CustomerCardVisit.On(calendarVisit, "Facial"), CustomerCardVisit.On(historyVisit, "Peeling")] });

        var appointments = await _stored.ForCustomer(client);
        var added = appointments.Single(appointment => appointment.Status.Id == AppointmentStatus.Performed.Value);
        var expectedAdded = new
        {
            ScheduledFor = new DateTimeOffset(historyVisit, TimeOnly.MinValue, TimeSpan.Zero),
            ExpectedEndTime = (DateTimeOffset?)new DateTimeOffset(historyVisit, TimeOnly.MaxValue, TimeSpan.Zero),
            Language = (string?)"sr"
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(appointments, Has.Count.EqualTo(2));
            Assert.That(appointments.Single(appointment => appointment.Status.Id == AppointmentStatus.Approved.Value).Description, Is.EqualTo("Facial"));
            Assert.That(new { added.ScheduledFor, added.ExpectedEndTime, added.Language }, Is.EqualTo(expectedAdded).UsingPropertiesComparer());
            Assert.That(appointments.Any(appointment => appointment.Status.Id == AppointmentStatus.Requested.Value), Is.False);
        }
    }

    [Test]
    public async Task ShouldListOnlyApprovedAndPerformedVisits()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0655556666"], Appointments = [CustomerCardVisit.On(new DateOnly(2026, 10, 1), "Massage")] };
        var client = await ClientWithAVisitAndARequest(desk, card, new DateOnly(2031, 6, 11), BookingWindow.Weekday(11));

        var shown = await VisitDates(desk.Staff, client);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _stored.ForCustomer(client), Has.Count.EqualTo(3));
            Assert.That(shown, Is.EqualTo([WireFormat.SerbianDate(new DateOnly(2031, 6, 11)), WireFormat.SerbianDate(new DateOnly(2026, 10, 1))]));
        }
    }

    [Test]
    public async Task ShouldSeedTheFourStatusesWithFixedIds()
    {
        var statuses = await _factory.QueryDatabase(async context => await context.Set<AppointmentStatusDto>()
            .OrderBy(status => status.Name)
            .Select(status => $"{status.Name}={status.Id}")
            .ToListAsync(TestContext.CurrentContext.CancellationToken));

        Assert.That(statuses, Is.EqualTo([
            "Approved=b14a3e57-15c6-4de2-bd70-431e00e14520",
            "Performed=4f8b1835-c724-4635-bef7-30b2f1c37965",
            "Rejected=26c7dd9f-b501-4116-8438-00a5549d2555",
            "Requested=c932c2d0-ac07-4f10-a1f9-a934175881f2"]));
    }

    [Test]
    public async Task ShouldGiveAnyStaffMemberTheFullRecordWithMedicalFields()
    {
        using var creator = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Diagnosis = "Psoriasis", Allergies = "Nickel" };
        var client = await creator.NewClient(card);
        using var colleague = await StaffAccount.SignedInClient(_factory);

        using var response = await colleague.Get($"api/customer/{client}");

        var record = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        var actual = new
        {
            Diagnosis = record.GetProperty("diagnosis").GetString(),
            Allergies = record.GetProperty("allergies").GetString(),
            Email = record.GetProperty("emails")[0].GetString()
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(actual, Is.EqualTo(new { Diagnosis = (string?)"Psoriasis", Allergies = (string?)"Nickel", Email = (string?)card.Email }).UsingPropertiesComparer());
        }
    }

    private static async Task<HttpStatusCode> Save(SalonDesk desk, CustomerCardBody card)
    {
        using var response = await desk.Staff.Put("api/customer", card);
        return response.StatusCode;
    }

    private static async Task<IReadOnlyList<string?>> VisitDates(MarushApiClient staff, Guid client)
    {
        using var response = await staff.Get($"api/customer/{client}");
        var record = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return [.. record.GetProperty("appointments").EnumerateArray().Select(visit => visit.GetProperty("date").GetString())];
    }

    // One Approved calendar visit plus one Requested online request, both on the card's own email and phone.
    private async Task<Guid> ClientWithAVisitAndARequest(SalonDesk desk, CustomerCardBody card, DateOnly calendarVisit, DateOnly requestDay)
    {
        var client = await desk.NewClient(card);
        _ = await desk.Place(CalendarEntryBody.ForCustomer(client, calendarVisit, Noon, new TimeOnly(13, 0)));
        _ = await _site.Book(OnlineBooking.On(requestDay, Noon) with { Email = card.Email, Phone = card.Phones[0] });
        return client;
    }
}
