namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>Which client an online request attaches to (Appointment.Service.Schedule, CustomerRetrievalRepository.FindCustomerBy).</summary>
public sealed class ReturningClientFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public ReturningClientFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task KeepStoredNameOnMatch()
    {
        var first = OnlineBooking.OnWeekday(2, SalonHours.Noon) with { Name = "Ana", Phone = "0641112222" };

        var match = await Match(first, first with { Name = "Anica", Time = WireFormat.Time(new TimeOnly(15, 0)) });

        match.ShouldEqual(ClientMatch.OneClient("Ana"));
    }

    [Test]
    public async Task CreateSecondOnEmailOnlyMatch()
    {
        var first = OnlineBooking.OnWeekday(3, SalonHours.Noon) with { Phone = "0641234567" };

        var match = await Match(first, first with { Phone = "0659999999" });

        match.ShouldEqual(ClientMatch.TwoClients(first.Name));
    }

    [Test]
    public async Task CreateSecondOnPhoneOnlyMatch()
    {
        var match = await Match(OnlineBooking.OnWeekday(3, SalonHours.OneHourAfterNoon) with { Phone = "0647778888" },
            OnlineBooking.OnWeekday(3, new TimeOnly(14, 0)) with { Phone = "0647778888" });

        match.ShouldEqual(ClientMatch.TwoClients("Ana"));
    }

    /// <summary>The incoming email is lower-cased (Customer constructor) before the exact-match lookup.</summary>
    [Test]
    public async Task MatchEmailIgnoringCase()
    {
        var first = OnlineBooking.OnWeekday(4, SalonHours.Noon);

        var match = await Match(first, first with { Email = first.Email.ToUpperInvariant() });

        match.ShouldEqual(ClientMatch.OneClient(first.Name));
    }

    private async Task<ClientMatch> Match(OnlineBooking first, OnlineBooking second)
    {
        _ = await _site.Book(first);
        _ = await _site.Book(second);
        var appointments = (await _stored.ForEmail(first.Email)).Concat(await _stored.ForEmail(second.Email)).DistinctBy(appointment => appointment.Id);
        return ClientMatch.From([.. appointments]);
    }
}
