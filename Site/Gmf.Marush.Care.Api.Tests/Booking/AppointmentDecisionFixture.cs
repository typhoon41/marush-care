using System.Net;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>GET api/appointment/decision: the owner's accept/reject link (AppointmentController.Decision).</summary>
public sealed class AppointmentDecisionFixture
{
    private const string ClientNotifiedPage = "https://marushcare.com/sr/klijent-obave%C5%A1ten";
    private const string SystemErrorPage = "https://marushcare.com/sr/gre%C5%A1ka/sistemska";
    private const string SerbianApprovalSubject = "Marush: Space of Care - zahtev za zakazivanje termina je odobren";
    private const string EnglishRejectionSubject = "Marush: Space of Care - appointment request has been rejected";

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

        var outcome = await Decide(links.Accept.AbsoluteUri, appointmentId, booking, "Višegradska 25/7");

        Assert.That(outcome, Is.EqualTo(Approved()).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldTakeTheConfirmationDateFromTheQuery()
    {
        var (booking, appointmentId) = await RequestAppointment();

        var outcome = await Decide(DecisionRoute(appointmentId, true, "01.01.2000 any text"), appointmentId, booking, "01.01.2000 any text");

        Assert.That(outcome, Is.EqualTo(Approved()).UsingPropertiesComparer());
    }

    // The {{date}} placeholder sits inside the AppointmentRejectedText resource, which is replaced before {{date}} is.
    [Test]
    public async Task ShouldRejectInTheStoredLanguageWithTheQueryDate()
    {
        var (booking, appointmentId) = await RequestAppointment("en");

        var outcome = await Decide(DecisionRoute(appointmentId, false, "31.12.2099 marker"), appointmentId, booking,
            "has rejected your request for 31.12.2099 marker");

        var expected = DecisionOutcome.Redirected(ClientNotifiedPage, AppointmentStatus.Rejected.Value) with
        {
            NewClientEmailSubjects = [EnglishRejectionSubject],
            NewClientEmailsMention = true
        };
        Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldIgnoreASecondDecision()
    {
        var (booking, appointmentId) = await RequestAppointment();
        var links = await OwnerDecisionLinks.For(_factory, appointmentId);
        using var accepted = await Open(links.Accept.AbsoluteUri);

        var outcome = await Decide(links.Reject.AbsoluteUri, appointmentId, booking);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(SystemErrorPage, AppointmentStatus.Approved.Value)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRedirectToTheErrorPageForAnUnknownAppointment()
    {
        var unknown = Guid.NewGuid();

        var outcome = await Decide(DecisionRoute(unknown, true, "01.01.2030"), unknown);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(SystemErrorPage, null)).UsingPropertiesComparer());
    }

    // A failed send detaches the decision, so the request stays Requested and can be decided again.
    [Test]
    public async Task ShouldKeepTheRequestPendingWhenTheEmailFails()
    {
        var (booking, appointmentId) = await RequestAppointment("ru");
        _factory.Emails.MakeUnreachable(booking.Email);

        var outcome = await Decide(DecisionRoute(appointmentId, true, "01.01.2030"), appointmentId, booking);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(SystemErrorPage, AppointmentStatus.Requested.Value)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRejectALinkWithoutDate()
    {
        var (booking, appointmentId) = await RequestAppointment();

        var outcome = await Decide($"api/appointment/decision?appointmentId={appointmentId}&accepted=true", appointmentId, booking);

        var expected = new DecisionOutcome(HttpStatusCode.BadRequest, null, AppointmentStatus.Requested.Value, [], null);
        Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    private static DecisionOutcome Approved() =>
        DecisionOutcome.Redirected(ClientNotifiedPage, AppointmentStatus.Approved.Value) with
        {
            NewClientEmailSubjects = [SerbianApprovalSubject],
            NewClientEmailsMention = true
        };

    private static string DecisionRoute(Guid appointmentId, bool accepted, string date) =>
        $"api/appointment/decision?appointmentId={appointmentId}&accepted={(accepted ? "true" : "false")}&date={date}";

    private async Task<(OnlineBooking Booking, Guid AppointmentId)> RequestAppointment(string language = "sr")
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(6), new TimeOnly(18, 15));
        return (booking, await _site.Request(booking, language));
    }

    private async Task<DecisionOutcome> Decide(string route, Guid appointmentId, OnlineBooking? booking = null, string? mention = null)
    {
        var emailsBefore = ClientEmails(booking).Count;
        using var response = await Open(route);
        var newEmails = ClientEmails(booking).Skip(emailsBefore).ToList();
        return new DecisionOutcome(response.StatusCode, response.Headers.TryGetValues("Location", out var location) ? location.Single() : null,
            (await _stored.ById(appointmentId))?.Status.Id, [.. newEmails.Select(email => email.Subject)],
            mention is null ? null : newEmails.Any(email => email.Content.Contains(mention, StringComparison.Ordinal)));
    }

    private IReadOnlyList<Gmf.Mail.Common.Models.EmailMessage> ClientEmails(OnlineBooking? booking) =>
        booking is null ? [] : _factory.Emails.DeliveredTo(booking.Email);

    private async Task<HttpResponseMessage> Open(string route)
    {
        using var owner = _factory.CreateApiClient();
        return await owner.Get(route);
    }
}
