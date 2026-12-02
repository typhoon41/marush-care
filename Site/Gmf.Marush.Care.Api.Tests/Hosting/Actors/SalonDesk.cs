using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>A signed-in staff member working the admin calendar and client cards.</summary>
public sealed class SalonDesk : IDisposable
{
    private readonly ClientCards _cards;

    private SalonDesk(MarushApiFactory factory, MarushApiClient staff)
    {
        _cards = new ClientCards(factory);
        Staff = staff;
    }

    public MarushApiClient Staff { get; }

    public static async Task<SalonDesk> SignIn(MarushApiFactory factory, string language = "sr") =>
        new(factory, await StaffAccount.SignedInClient(factory, language));

    public async Task<Guid> NewClient(CustomerCardBody card) => await _cards.Create(Staff, card);

    public async Task<Guid> NewClient() => await NewClient(new CustomerCardBody());

    public async Task<HttpStatusCode> Place(CalendarEntryBody entry)
    {
        using var response = await Staff.Post("api/calendar/entry", entry);
        return response.StatusCode;
    }

    // Places an entry a test needs as setup; anything but 201 means the arrangement itself is broken.
    public async Task Schedule(CalendarEntryBody entry)
    {
        var status = await Place(entry);
        if (status != HttpStatusCode.Created)
        {
            throw new InvalidOperationException($"The calendar entry was answered with {status}.");
        }
    }

    public async Task<HttpStatusCode> Edit(Guid entryId, CalendarEntryBody entry)
    {
        using var response = await Staff.Put($"api/calendar/entry/{entryId}", entry);
        return response.StatusCode;
    }

    public async Task<HttpStatusCode> Delete(Guid entryId)
    {
        using var response = await Staff.Delete($"api/calendar/entry/{entryId}");
        return response.StatusCode;
    }

    public void Dispose() => Staff.Dispose();
}
