using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>A signed-in staff member working the admin calendar and client cards.</summary>
public sealed class SalonDesk : IDisposable
{
    private readonly ClientCards _cards;
    private readonly StoredAppointments _stored;

    private SalonDesk(MarushApiFactory factory, MarushApiClient staff)
    {
        _cards = new ClientCards(factory);
        _stored = new StoredAppointments(factory);
        Staff = staff;
    }

    public MarushApiClient Staff { get; }

    public static async Task<SalonDesk> SignIn(MarushApiFactory factory, string language = Language.Serbian) =>
        new(factory, await StaffAccount.SignedInClient(factory, language));

    public async Task<Guid> NewClient(CustomerCardBody card) => await _cards.Create(Staff, card);

    public async Task<Guid> NewClient() => await NewClient(new CustomerCardBody());

    public async Task<HttpResponseMessage> SendNewClient(CustomerCardBody card) => await Staff.Post(ApiRoute.Customer, card);

    public async Task<HttpStatusCode> ListClients(int pageNumber, int pageSize)
    {
        using var response = await Staff.Post(ApiRoute.AllCustomers, new ClientListQuery(pageNumber, pageSize));
        return response.StatusCode;
    }

    public async Task<HttpStatusCode> Save(CustomerCardBody card)
    {
        using var response = await Staff.Put(ApiRoute.Customer, card);
        return response.StatusCode;
    }

    public async Task<HttpStatusCode> Place(CalendarEntryBody entry)
    {
        using var response = await Staff.Post(ApiRoute.CalendarEntry, entry);
        return response.StatusCode;
    }

    public async Task<ValidationAnswer> Validate(CalendarEntryBody entry, string field)
    {
        using var response = await Staff.Post(ApiRoute.CalendarEntry, entry);
        return await ValidationAnswer.Read(response, field);
    }

    /// <summary>Places an entry a test needs as setup; anything but 201 means the arrangement itself is broken.</summary>
    public async Task Schedule(CalendarEntryBody entry)
    {
        var status = await Place(entry);
        if (status != HttpStatusCode.Created)
        {
            throw new InvalidOperationException($"The calendar entry was answered with {status}.");
        }
    }

    public async Task<ScheduledVisit> ScheduleNewClient(CustomerCardBody card, DateOnly day, TimeOnly start, TimeOnly end)
    {
        ArgumentNullException.ThrowIfNull(card);
        var client = await NewClient(card);
        var entry = CalendarEntryBody.ForCustomer(client, day, start, end);
        await Schedule(entry);
        var stored = await _stored.SingleEntryForCustomer(client);
        return new ScheduledVisit(client, stored.AppointmentId, stored.Id, entry);
    }

    public async Task<HttpStatusCode> Edit(Guid entryId, CalendarEntryBody entry)
    {
        using var response = await Staff.Put(ApiRoute.CalendarEntryById(entryId), entry);
        return response.StatusCode;
    }

    /// <summary>Marks a day non-working, as the calendar's day header does; anything but 204 breaks the arrangement.</summary>
    public async Task CloseDay(DateOnly day)
    {
        using var response = await Staff.Post(ApiRoute.CalendarNote, CalendarNoteBody.NonWorkingDay(day));
        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException($"The non-working day note was answered with {response.StatusCode}.");
        }
    }

    public async Task<HttpStatusCode> Delete(Guid entryId)
    {
        using var response = await Staff.Delete(ApiRoute.CalendarEntryById(entryId));
        return response.StatusCode;
    }

    public void Dispose() => Staff.Dispose();
}
