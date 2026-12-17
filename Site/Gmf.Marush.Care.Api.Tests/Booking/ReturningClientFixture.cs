namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>Which client an online request attaches to (Appointment.Service.Schedule, CustomerRetrievalRepository.FindCustomerBy).</summary>
public sealed class ReturningClientFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;
    private readonly ClientCards _cards;

    public ReturningClientFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task KeepStoredNameOnMatch()
    {
        var first = OnlineBooking.OnWeekday(2, SalonHours.Noon);

        var match = await Match(first, first with { Name = ClientName.Anica.Name, Time = WireFormat.Time(new TimeOnly(15, 0)) });

        match.ShouldEqual(ClientMatch.OneClient(ClientName.Ana.Name));
    }

    [Test]
    public async Task CreateSecondOnEmailOnlyMatch()
    {
        var first = OnlineBooking.OnWeekday(3, SalonHours.Noon);

        var match = await Match(first, first with { Phone = PhoneNumber.Unique() });

        match.ShouldEqual(ClientMatch.TwoClients(first.Name));
    }

    [Test]
    public async Task CreateSecondOnPhoneOnlyMatch()
    {
        var first = OnlineBooking.OnWeekday(3, SalonHours.OneHourAfterNoon);

        var match = await Match(first, OnlineBooking.OnWeekday(3, new TimeOnly(14, 0)) with { Phone = first.Phone });

        match.ShouldEqual(ClientMatch.TwoClients(first.Name));
    }

    /// <summary>The incoming email is lower-cased (Customer constructor) before the exact-match lookup.</summary>
    [Test]
    public async Task MatchEmailIgnoringCase()
    {
        var first = OnlineBooking.OnWeekday(4, SalonHours.Noon);

        var match = await Match(first, first with { Email = first.Email.ToUpperInvariant() });

        match.ShouldEqual(ClientMatch.OneClient(first.Name));
    }

    /// <summary>A client created on the calendar has no email, so a later online request finds it by phone and gives it one.</summary>
    [Test]
    public async Task MatchClientWithoutEmailByPhone()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        var client = NewClientBody.For(ClientName.Sara);
        await desk.Schedule(CalendarEntryBody.ForNewClient(client, new DateOnly(2031, 7, 1), SalonHours.Eleven, SalonHours.Noon));
        var booking = OnlineBooking.OnWeekday(5, SalonHours.Noon) with { Phone = client.Phone };

        _ = await _site.Book(booking);

        var clients = await _cards.AllIdsForPhone(client.Phone);
        PhoneMatch.From(clients, await _cards.Stored(clients[0])).ShouldEqual(PhoneMatch.OneClient(ClientName.Sara, booking.Email));
    }

    private async Task<ClientMatch> Match(OnlineBooking first, OnlineBooking second)
    {
        _ = await _site.Book(first);
        _ = await _site.Book(second);
        var appointments = (await _stored.ForEmail(first.Email)).Concat(await _stored.ForEmail(second.Email)).DistinctBy(appointment => appointment.Id);
        return ClientMatch.From([.. appointments]);
    }
}
