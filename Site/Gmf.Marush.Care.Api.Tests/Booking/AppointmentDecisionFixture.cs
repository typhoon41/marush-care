using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>GET api/appointment/decision: the owner's accept/reject link (AppointmentController.Decision).</summary>
public sealed class AppointmentDecisionTests
{
    private readonly MarushApiFactory _factory = new();
    private const string ClientNotifiedPage = "https://marushcare.com/sr/klijent-obave%C5%A1ten";
    private const string SystemErrorPage = "https://marushcare.com/sr/gre%C5%A1ka/sistemska";

    private readonly StoredAppointments _stored;

    public AppointmentDecisionTests()
    {
        _stored = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule037_Rule042_AcceptLinkIsAnAnonymousGet_Redirects302ToTheSerbianPage_AndTheApprovalIsCommitted()
    {
        var (booking, appointmentId) = await RequestAppointment("sr");
        var links = await OwnerDecisionLinks.For(_factory, appointmentId);
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get(links.Accept.AbsoluteUri);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.GetValues("Location").Single(), Is.EqualTo(ClientNotifiedPage));
        Assert.That((await _stored.ById(appointmentId))?.Status.Id, Is.EqualTo(AppointmentStatus.Approved.Value));
        var confirmation = _factory.Emails.DeliveredTo(booking.Email).Single(message => message.Subject.EndsWith("je odobren", StringComparison.Ordinal));
        Assert.That(confirmation.Content, Does.Contain("Višegradska 25/7"));
    }

    [Test]
    public async Task Rule037_TheDateInTheConfirmationEmailIsTakenFromTheQueryString()
    {
        var (booking, appointmentId) = await RequestAppointment("sr");
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get($"api/appointment/decision?appointmentId={appointmentId}&accepted=true&date=01.01.2000 any text");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var confirmation = _factory.Emails.DeliveredTo(booking.Email)[^1];
        Assert.That(confirmation.Content, Does.Contain("01.01.2000 any text"));
    }

    // The {{date}} placeholder sits inside the AppointmentRejectedText resource, which is replaced before {{date}} is.
    [Test]
    public async Task Rule037_RejectLink_SetsRejected_SendsTheRejectionEmailInTheStoredLanguage_WithTheQueryDate()
    {
        var (booking, appointmentId) = await RequestAppointment("en");
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get($"api/appointment/decision?appointmentId={appointmentId}&accepted=false&date=31.12.2099 marker");

        Assert.That(response.Headers.GetValues("Location").Single(), Is.EqualTo(ClientNotifiedPage));
        Assert.That((await _stored.ById(appointmentId))?.Status.Id, Is.EqualTo(AppointmentStatus.Rejected.Value));
        var rejection = _factory.Emails.DeliveredTo(booking.Email)[^1];
        Assert.That(rejection.Subject, Is.EqualTo("Marush: Space of Care - appointment request has been rejected"));
        Assert.That(rejection.Content, Does.Contain("has rejected your request for 31.12.2099 marker"));
    }

    [Test]
    public async Task Rule047_DecisionOnlyFromRequested_SecondDecisionChangesNothing()
    {
        var (booking, appointmentId) = await RequestAppointment("sr");
        var links = await OwnerDecisionLinks.For(_factory, appointmentId);
        using var owner = _factory.CreateApiClient();
        using var accepted = await owner.Get(links.Accept.AbsoluteUri);
        var emailsAfterAccept = _factory.Emails.DeliveredTo(booking.Email).Count;

        using var rejected = await owner.Get(links.Reject.AbsoluteUri);

        Assert.That(rejected.Headers.GetValues("Location").Single(), Is.EqualTo(SystemErrorPage));
        Assert.That((await _stored.ById(appointmentId))?.Status.Id, Is.EqualTo(AppointmentStatus.Approved.Value));
        Assert.That(_factory.Emails.DeliveredTo(booking.Email).Count, Is.EqualTo(emailsAfterAccept));
    }

    [Test]
    public async Task Rule047_UnknownAppointment_RedirectsToTheErrorPage()
    {
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get($"api/appointment/decision?appointmentId={Guid.NewGuid()}&accepted=true&date=01.01.2030");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.GetValues("Location").Single(), Is.EqualTo(SystemErrorPage));
    }

    // RULE-048: a failed send detaches the decision, so the request stays Requested and can be decided again.
    [Test]
    public async Task Rule047_Rule048_FailedDecisionEmail_LeavesTheRequestRequested()
    {
        var (booking, appointmentId) = await RequestAppointment("ru");
        _factory.Emails.MakeUnreachable(booking.Email);
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get($"api/appointment/decision?appointmentId={appointmentId}&accepted=true&date=01.01.2030");

        Assert.That(response.Headers.GetValues("Location").Single(), Is.EqualTo(SystemErrorPage));
        Assert.That((await _stored.ById(appointmentId))?.Status.Id, Is.EqualTo(AppointmentStatus.Requested.Value));
    }

    [Test]
    public async Task Rule037_MissingDate_Returns400()
    {
        var (_, appointmentId) = await RequestAppointment("sr");
        using var owner = _factory.CreateApiClient();

        using var response = await owner.Get($"api/appointment/decision?appointmentId={appointmentId}&accepted=true");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _stored.ById(appointmentId))?.Status.Id, Is.EqualTo(AppointmentStatus.Requested.Value));
    }

    private async Task<(OnlineBooking Booking, Guid AppointmentId)> RequestAppointment(string language)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(18, 15));
        using var visitor = _factory.CreateApiClient(language);
        using var response = await visitor.Post("api/appointment", booking);
        _ = response.EnsureSuccessStatusCode();
        return (booking, (await _stored.SingleForEmail(booking.Email)).Id);
    }
}
