using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>Which client an online request attaches to (Appointment.Service.Schedule, CustomerRetrievalRepository.FindCustomerBy).</summary>
public sealed class ReturningClientFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;
    private readonly PublicSite _site;

    public ReturningClientFixture()
    {
        _stored = new(_factory);
        _cards = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldAttachToTheExistingClientAndKeepTheStoredName()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(2), new TimeOnly(12, 0)) with { Name = "Ana", Phone = "0641112222" };

        await RequestBoth(first, first with { Name = "Anica", Time = WireFormat.Time(new TimeOnly(15, 0)) });

        var appointments = await _stored.ForEmail(first.Email);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(appointments, Has.Count.EqualTo(2));
            Assert.That(appointments.Select(appointment => appointment.CustomerId).Distinct(), Has.Exactly(1).Items);
            Assert.That(await _cards.AllIdsFor(first.Email), Has.Exactly(1).Items);
            Assert.That(appointments.Select(appointment => appointment.Customer.Name), Is.All.EqualTo("Ana"));
        }
    }

    [Test]
    public async Task ShouldCreateASecondClientWhenOnlyTheEmailMatches()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(12, 0)) with { Phone = "0641234567" };

        await RequestBoth(first, first with { Phone = "0659999999" });

        Assert.That(await _cards.AllIdsFor(first.Email), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ShouldCreateASecondClientWhenOnlyThePhoneMatches()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(13, 0)) with { Phone = "0647778888" };
        var second = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(14, 0)) with { Phone = "0647778888" };

        await RequestBoth(first, second);

        Assert.That((await _stored.SingleForEmail(second.Email)).CustomerId, Is.Not.EqualTo((await _stored.SingleForEmail(first.Email)).CustomerId));
    }

    // The incoming email is lower-cased (Customer constructor) before the exact-match lookup.
    [Test]
    public async Task ShouldMatchTheEmailCaseInsensitively()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0));

        await RequestBoth(first, first with { Email = first.Email.ToUpperInvariant() });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _stored.ForEmail(first.Email), Has.Count.EqualTo(2));
            Assert.That(await _cards.AllIdsFor(first.Email), Has.Exactly(1).Items);
        }
    }

    private async Task RequestBoth(OnlineBooking first, OnlineBooking second) =>
        Assert.That(new[] { await _site.Book(first), await _site.Book(second) }, Is.All.EqualTo(HttpStatusCode.OK));
}
