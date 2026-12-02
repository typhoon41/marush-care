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
    public async Task ShouldAttachToTheExistingClientAndKeepTheStoredName()
    {
        var first = OnlineBooking.OnWeekday(2, SalonHours.Noon) with { Name = "Ana", Phone = "0641112222" };

        var match = await Match(first, first with { Name = "Anica", Time = WireFormat.Time(new TimeOnly(15, 0)) });

        Assert.That(match, Is.EqualTo(ClientMatch.OneClient("Ana")).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldCreateASecondClientWhenOnlyTheEmailMatches()
    {
        var first = OnlineBooking.OnWeekday(3, SalonHours.Noon) with { Phone = "0641234567" };

        var match = await Match(first, first with { Phone = "0659999999" });

        Assert.That(match, Is.EqualTo(ClientMatch.TwoClients(first.Name)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldCreateASecondClientWhenOnlyThePhoneMatches()
    {
        var match = await Match(OnlineBooking.OnWeekday(3, SalonHours.OneHourAfterNoon) with { Phone = "0647778888" },
            OnlineBooking.OnWeekday(3, new TimeOnly(14, 0)) with { Phone = "0647778888" });

        Assert.That(match, Is.EqualTo(ClientMatch.TwoClients("Ana")).UsingPropertiesComparer());
    }

    // The incoming email is lower-cased (Customer constructor) before the exact-match lookup.
    [Test]
    public async Task ShouldMatchTheEmailCaseInsensitively()
    {
        var first = OnlineBooking.OnWeekday(4, SalonHours.Noon);

        var match = await Match(first, first with { Email = first.Email.ToUpperInvariant() });

        Assert.That(match, Is.EqualTo(ClientMatch.OneClient(first.Name)).UsingPropertiesComparer());
    }

    private async Task<ClientMatch> Match(OnlineBooking first, OnlineBooking second)
    {
        // Both answers are 200 when both rows exist; the match counts them.
        _ = await _site.Book(first);
        _ = await _site.Book(second);
        var appointments = (await _stored.ForEmail(first.Email)).Concat(await _stored.ForEmail(second.Email)).DistinctBy(appointment => appointment.Id);
        return ClientMatch.From([.. appointments]);
    }
}
