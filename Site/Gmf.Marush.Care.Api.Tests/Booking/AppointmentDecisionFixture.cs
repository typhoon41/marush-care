using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Mail.Common.Models;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>GET api/appointment/decision: the owner's accept/reject link (AppointmentController.Decision).</summary>
public sealed class AppointmentDecisionFixture
{
    private const string ClientNotifiedPage = "https://marushcare.com/sr/klijent-obave%C5%A1ten";
    private const string SystemErrorPage = "https://marushcare.com/sr/gre%C5%A1ka/sistemska";

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public AppointmentDecisionFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldApproveAndRedirectFromTheAnonymousAcceptLink()
    {
        var (booking, appointmentId) = await RequestAppointment();
        var links = await OwnerDecisionLinks.For(_factory, appointmentId);

        using var response = await Open(links.Accept.AbsoluteUri);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(RedirectTarget(response), Is.EqualTo(ClientNotifiedPage));
            Assert.That(await StatusOf(appointmentId), Is.EqualTo(AppointmentStatus.Approved.Value));
            Assert.That(Confirmation(booking).Content, Does.Contain("Višegradska 25/7"));
        }
    }

    [Test]
    public async Task ShouldTakeTheConfirmationDateFromTheQuery()
    {
        var (booking, appointmentId) = await RequestAppointment();

        using var response = await Open(DecisionRoute(appointmentId, true, "01.01.2000 any text"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(LastEmailTo(booking).Content, Does.Contain("01.01.2000 any text"));
        }
    }

    // The {{date}} placeholder sits inside the AppointmentRejectedText resource, which is replaced before {{date}} is.
    [Test]
    public async Task ShouldRejectInTheStoredLanguageWithTheQueryDate()
    {
        var (booking, appointmentId) = await RequestAppointment("en");

        using var response = await Open(DecisionRoute(appointmentId, false, "31.12.2099 marker"));

        var rejection = LastEmailTo(booking);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(RedirectTarget(response), Is.EqualTo(ClientNotifiedPage));
            Assert.That(await StatusOf(appointmentId), Is.EqualTo(AppointmentStatus.Rejected.Value));
            Assert.That(rejection.Subject, Is.EqualTo("Marush: Space of Care - appointment request has been rejected"));
            Assert.That(rejection.Content, Does.Contain("has rejected your request for 31.12.2099 marker"));
        }
    }

    [Test]
    public async Task ShouldIgnoreASecondDecision()
    {
        var (booking, appointmentId) = await RequestAppointment();
        var links = await OwnerDecisionLinks.For(_factory, appointmentId);
        using var accepted = await Open(links.Accept.AbsoluteUri);
        var emailsAfterAccept = _factory.Emails.DeliveredTo(booking.Email).Count;

        using var rejected = await Open(links.Reject.AbsoluteUri);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(RedirectTarget(rejected), Is.EqualTo(SystemErrorPage));
            Assert.That(await StatusOf(appointmentId), Is.EqualTo(AppointmentStatus.Approved.Value));
            Assert.That(_factory.Emails.DeliveredTo(booking.Email), Has.Count.EqualTo(emailsAfterAccept));
        }
    }

    [Test]
    public async Task ShouldRedirectToTheErrorPageForAnUnknownAppointment()
    {
        using var response = await Open(DecisionRoute(Guid.NewGuid(), true, "01.01.2030"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(RedirectTarget(response), Is.EqualTo(SystemErrorPage));
        }
    }

    // A failed send detaches the decision, so the request stays Requested and can be decided again.
    [Test]
    public async Task ShouldKeepTheRequestPendingWhenTheEmailFails()
    {
        var (booking, appointmentId) = await RequestAppointment("ru");
        _factory.Emails.MakeUnreachable(booking.Email);

        using var response = await Open(DecisionRoute(appointmentId, true, "01.01.2030"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(RedirectTarget(response), Is.EqualTo(SystemErrorPage));
            Assert.That(await StatusOf(appointmentId), Is.EqualTo(AppointmentStatus.Requested.Value));
        }
    }

    [Test]
    public async Task ShouldRejectALinkWithoutDate()
    {
        var (_, appointmentId) = await RequestAppointment();

        using var response = await Open($"api/appointment/decision?appointmentId={appointmentId}&accepted=true");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await StatusOf(appointmentId), Is.EqualTo(AppointmentStatus.Requested.Value));
        }
    }

    private static string DecisionRoute(Guid appointmentId, bool accepted, string date) =>
        $"api/appointment/decision?appointmentId={appointmentId}&accepted={(accepted ? "true" : "false")}&date={date}";

    private static string RedirectTarget(HttpResponseMessage response) => response.Headers.GetValues("Location").Single();

    private async Task<(OnlineBooking Booking, Guid AppointmentId)> RequestAppointment(string language = "sr")
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(18, 15));
        return (booking, await _site.Request(booking, language));
    }

    private async Task<HttpResponseMessage> Open(string route)
    {
        using var owner = _factory.CreateApiClient();
        return await owner.Get(route);
    }

    private async Task<Guid?> StatusOf(Guid appointmentId) => (await _stored.ById(appointmentId))?.Status.Id;

    private EmailMessage Confirmation(OnlineBooking booking) =>
        _factory.Emails.DeliveredTo(booking.Email).Single(message => message.Subject.EndsWith("je odobren", StringComparison.Ordinal));

    private EmailMessage LastEmailTo(OnlineBooking booking) => _factory.Emails.DeliveredTo(booking.Email)[^1];
}
