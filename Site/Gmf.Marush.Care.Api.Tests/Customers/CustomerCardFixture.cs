using System.Net;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Api.Tests.Customers;

/// <summary>The client card (api/customer): which visits it shows and what saving it does (CustomerModificationRepository.SetAppointmentsFor).</summary>
public sealed class CustomerCardFixture
{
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
    public async Task AddPerformedKeepListedDeleteRest()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0653334444"] };
        var calendarVisit = new DateOnly(2031, 6, 10);
        var historyVisit = new DateOnly(2026, 11, 1);
        var client = await ClientWithAVisitAndARequest(desk, card, calendarVisit, BookingWindow.Weekday(10));

        var saved = await Save(desk, card with { Id = client, Appointments = [CustomerCardVisit.On(calendarVisit, "Facial"), CustomerCardVisit.On(historyVisit, "Peeling")] });

        var expected = new CardSave(HttpStatusCode.NoContent,
        [
            StoredVisit.WholeDay(AppointmentStatus.Performed.Value, "Peeling", historyVisit),
            StoredVisit.OnCalendar(AppointmentStatus.Approved.Value, "Facial", calendarVisit, SalonHours.Noon, SalonHours.OneHourAfterNoon)
        ]);
        saved.ShouldEqual(expected);
    }

    [Test]
    public async Task ListApprovedAndPerformedVisitsOnly()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0655556666"], Appointments = [CustomerCardVisit.On(new DateOnly(2026, 10, 1), "Massage")] };
        var client = await ClientWithAVisitAndARequest(desk, card, new DateOnly(2031, 6, 11), BookingWindow.Weekday(11));

        var record = await ClientRecord.Load(desk.Staff, client);

        var expected = new CardView(3, [WireFormat.SerbianDate(new DateOnly(2031, 6, 11)), WireFormat.SerbianDate(new DateOnly(2026, 10, 1))]);
        var view = new CardView((await _stored.ForCustomer(client)).Count, record.VisitDates);
        view.ShouldEqual(expected);
    }

    [Test]
    public async Task ClearVisitEmailWithLastEmail()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Phones = ["0653330001"] };
        var visit = await desk.ScheduleNewClient(card, new DateOnly(2031, 6, 12), SalonHours.Noon, SalonHours.OneHourAfterNoon);

        var status = await desk.Save(card with { Id = visit.ClientId, Emails = [] });

        new VisitEmail(status, (await _stored.ById(visit.AppointmentId))?.Email).ShouldEqual(new VisitEmail(HttpStatusCode.NoContent, null));
    }

    [Test]
    public async Task StoreHistoryVisitWithoutEmail()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Emails = [], Phones = ["0653330002"], Appointments = [CustomerCardVisit.On(new DateOnly(2026, 9, 1), "Facial")] };

        using var response = await desk.SendNewClient(card);

        var client = (await new ClientCards(_factory).AllIdsForPhone("0653330002")).Single();
        var stored = (await _stored.ForCustomer(client)).Single();
        new VisitEmail(response.StatusCode, stored.Email).ShouldEqual(new VisitEmail(HttpStatusCode.Created, null));
    }

    [Test]
    public async Task SeedFourStatusesWithFixedIds()
    {
        var statuses = await _factory.QueryDatabase(async context => await context.Set<AppointmentStatusDto>()
            .OrderBy(status => status.Name)
            .Select(status => $"{status.Name}={status.Id}")
            .ToListAsync(TestContext.CurrentContext.CancellationToken));

        statuses.ShouldEqual([
            "Approved=b14a3e57-15c6-4de2-bd70-431e00e14520",
            "Performed=4f8b1835-c724-4635-bef7-30b2f1c37965",
            "Rejected=26c7dd9f-b501-4116-8438-00a5549d2555",
            "Requested=c932c2d0-ac07-4f10-a1f9-a934175881f2"]);
    }

    [Test]
    public async Task ShowMedicalFieldsToAnyStaff()
    {
        using var creator = await SalonDesk.SignIn(_factory);
        var card = new CustomerCardBody { Diagnosis = "Psoriasis", Allergies = "Nickel" };
        var client = await creator.NewClient(card);
        using var colleague = await SalonDesk.SignIn(_factory);

        var record = await ClientRecord.Load(colleague.Staff, client);

        record.ShouldEqual(new ClientRecord(HttpStatusCode.OK, card.Diagnosis, card.Allergies, card.Email, []));
    }

    private async Task<CardSave> Save(SalonDesk desk, CustomerCardBody card)
    {
        var status = await desk.Save(card);
        var visits = await _stored.ForCustomer(card.Id ?? Guid.Empty);
        return new CardSave(status, [.. visits.OrderBy(visit => visit.ScheduledFor).Select(StoredVisit.From)]);
    }

    private async Task<Guid> ClientWithAVisitAndARequest(SalonDesk desk, CustomerCardBody card, DateOnly calendarVisit, DateOnly requestDay)
    {
        var visit = await desk.ScheduleNewClient(card, calendarVisit, SalonHours.Noon, SalonHours.OneHourAfterNoon);
        _ = await _site.Book(OnlineBooking.On(requestDay, SalonHours.Noon) with { Email = card.Email, Phone = card.Phones[0] });
        return visit.ClientId;
    }
}
