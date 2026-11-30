using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>Which client an online request attaches to (Appointment.Service.Schedule, CustomerRetrievalRepository.FindCustomerBy).</summary>
public sealed class ReturningClientTests
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly ClientCards _cards;

    public ReturningClientTests()
    {
        _stored = new(_factory);
        _cards = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule036_SameEmailAndPhone_AttachesToTheExistingClient_AndKeepsTheStoredName()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(2), new TimeOnly(12, 0)) with { Name = "Ana", Phone = "0641112222" };
        var second = first with { Name = "Anica", Time = WireFormat.Time(new TimeOnly(15, 0)) };

        Assert.That(await Book(first), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await Book(second), Is.EqualTo(HttpStatusCode.OK));

        var appointments = await _stored.ForEmail(first.Email);
        Assert.That(appointments.Count, Is.EqualTo(2));
        Assert.That(appointments.Select(appointment => appointment.CustomerId).Distinct(), Has.Exactly(1).Items);
        Assert.That(await _cards.AllIdsFor(first.Email), Has.Exactly(1).Items);
        Assert.That(appointments.Select(appointment => appointment.Customer.Name), Is.All.EqualTo("Ana"));
    }

    [Test]
    public async Task Rule036_SameEmailWithAnotherPhone_CreatesASecondClient()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(12, 0)) with { Phone = "0641234567" };
        var second = first with { Phone = "0659999999" };

        Assert.That(await Book(first), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await Book(second), Is.EqualTo(HttpStatusCode.OK));

        Assert.That((await _cards.AllIdsFor(first.Email)).Count, Is.EqualTo(2));
    }

    [Test]
    public async Task Rule036_SamePhoneWithAnotherEmail_CreatesASecondClient()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(13, 0)) with { Phone = "0647778888" };
        var second = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(14, 0)) with { Phone = "0647778888" };

        Assert.That(await Book(first), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await Book(second), Is.EqualTo(HttpStatusCode.OK));

        var firstClient = (await _stored.SingleForEmail(first.Email)).CustomerId;
        var secondClient = (await _stored.SingleForEmail(second.Email)).CustomerId;
        Assert.That(secondClient, Is.Not.EqualTo(firstClient));
    }

    // The incoming email is lower-cased (Customer constructor) before the exact-match lookup.
    [Test]
    public async Task Rule036_EmailIsLowerCasedBeforeMatching()
    {
        var first = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0));
        var shouted = first with { Email = first.Email.ToUpperInvariant() };

        Assert.That(await Book(first), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await Book(shouted), Is.EqualTo(HttpStatusCode.OK));

        Assert.That((await _stored.ForEmail(first.Email)).Count, Is.EqualTo(2));
        Assert.That(await _cards.AllIdsFor(first.Email), Has.Exactly(1).Items);
    }

    private async Task<HttpStatusCode> Book(OnlineBooking booking)
    {
        using var visitor = _factory.CreateApiClient();
        using var response = await visitor.Post("api/appointment", booking);
        return response.StatusCode;
    }
}
