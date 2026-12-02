using System.Net;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>GET api/appointment/decision: the owner's accept/reject link (AppointmentController.Decision).</summary>
public sealed class AppointmentDecisionFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;
    private readonly SalonOwner _owner;

    public AppointmentDecisionFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
        _owner = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldApproveAndRedirectFromTheAnonymousAcceptLink()
    {
        var (booking, appointmentId) = await RequestAppointment();
        var links = await _owner.LinksFor(appointmentId);

        var outcome = await Decide(links.Accept.AbsoluteUri, appointmentId, booking, "Višegradska 25/7");

        Assert.That(outcome, Is.EqualTo(Approved()).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldTakeTheConfirmationDateFromTheQuery()
    {
        var (booking, appointmentId) = await RequestAppointment();

        var outcome = await Decide(ApiRoute.Decision(appointmentId, true, "01.01.2000 any text"), appointmentId, booking, "01.01.2000 any text");

        Assert.That(outcome, Is.EqualTo(Approved()).UsingPropertiesComparer());
    }

    // The {{date}} placeholder sits inside the AppointmentRejectedText resource, which is replaced before {{date}} is.
    [Test]
    public async Task ShouldRejectInTheStoredLanguageWithTheQueryDate()
    {
        var (booking, appointmentId) = await RequestAppointment(Language.English);

        var outcome = await Decide(ApiRoute.Decision(appointmentId, false, "31.12.2099 marker"), appointmentId, booking,
            "has rejected your request for 31.12.2099 marker");

        var expected = DecisionOutcome.Redirected(Page.ClientNotified, AppointmentStatus.Rejected.Value) with
        {
            NewClientEmailSubjects = [EmailSubject.EnglishRejection],
            NewClientEmailsMention = true
        };
        Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldIgnoreASecondDecision()
    {
        var (booking, appointmentId) = await RequestAppointment();
        var links = await _owner.LinksFor(appointmentId);
        using var accepted = await _owner.Open(links.Accept.AbsoluteUri);

        var outcome = await Decide(links.Reject.AbsoluteUri, appointmentId, booking);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(Page.SystemError, AppointmentStatus.Approved.Value)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRedirectToTheErrorPageForAnUnknownAppointment()
    {
        var unknown = Guid.NewGuid();

        var outcome = await Decide(ApiRoute.Decision(unknown, true, "01.01.2030"), unknown);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(Page.SystemError, null)).UsingPropertiesComparer());
    }

    // A failed send detaches the decision, so the request stays Requested and can be decided again.
    [Test]
    public async Task ShouldKeepTheRequestPendingWhenTheEmailFails()
    {
        var (booking, appointmentId) = await RequestAppointment(Language.Russian);
        _factory.Emails.MakeUnreachable(booking.Email);

        var outcome = await Decide(ApiRoute.Decision(appointmentId, true, "01.01.2030"), appointmentId, booking);

        Assert.That(outcome, Is.EqualTo(DecisionOutcome.Redirected(Page.SystemError, AppointmentStatus.Requested.Value)).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldRejectALinkWithoutDate()
    {
        var (booking, appointmentId) = await RequestAppointment();

        var outcome = await Decide(ApiRoute.DecisionWithoutDate(appointmentId, true), appointmentId, booking);

        var expected = new DecisionOutcome(HttpStatusCode.BadRequest, null, AppointmentStatus.Requested.Value, [], null);
        Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    private static DecisionOutcome Approved() =>
        DecisionOutcome.Redirected(Page.ClientNotified, AppointmentStatus.Approved.Value) with
        {
            NewClientEmailSubjects = [EmailSubject.SerbianApproval],
            NewClientEmailsMention = true
        };

    private async Task<(OnlineBooking Booking, Guid AppointmentId)> RequestAppointment(string language = Language.Serbian)
    {
        var booking = OnlineBooking.OnWeekday(6, new TimeOnly(18, 15));
        return (booking, await _site.Request(booking, language));
    }

    private async Task<DecisionOutcome> Decide(string route, Guid appointmentId, OnlineBooking? booking = null, string? mention = null)
    {
        var mark = _factory.Emails.Mark();
        using var response = await _owner.Open(route);
        var newEmails = booking is null ? [] : _factory.Emails.DeliveredToSince(mark, booking.Email);
        return new DecisionOutcome(response.StatusCode, response.Headers.TryGetValues("Location", out var location) ? location.Single() : null,
            (await _stored.ById(appointmentId))?.Status.Id, [.. newEmails.Select(email => email.Subject)],
            mention is null ? null : newEmails.Any(email => email.Content.Contains(mention, StringComparison.Ordinal)));
    }
}
