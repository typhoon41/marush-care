using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>
/// The owner's decision links (AppointmentController.PreviewDecision and Decide): each opens the confirmation page with
/// a signed token, the page previews it with a GET and decides only on a POST.
/// </summary>
public sealed class AppointmentDecisionFixture
{
    private static readonly TimeOnly Start = new(18, 15);

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;
    private readonly SalonOwner _owner;
    private readonly DecisionTokens _tokens;

    public AppointmentDecisionFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
        _owner = new(_factory);
        _tokens = new(_factory);
    }

    private static DateOnly Day => BookingWindow.Weekday(6);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    /// <summary>The token rides in the fragment, never in the query, so no request line or server log carries it.</summary>
    [Test]
    public async Task LinkToSiteConfirmationPage()
    {
        var (_, links) = await RequestAppointment();

        IReadOnlyList<string> parts = [.. PageAndQuery(links.Accept), .. PageAndQuery(links.Reject)];

        parts.ShouldEqual(["https://site.marush.test/sr/odluka-o-terminu", "", "https://site.marush.test/sr/odluka-o-terminu", ""]);
    }

    [Test]
    public async Task PreviewWithoutDeciding()
    {
        var (_, links) = await RequestAppointment();

        var outcome = await Preview(links);

        outcome.ShouldEqual(new PreviewOutcome(HttpStatusCode.OK, new PreviewBody(true, StartIn(Language.Serbian)), AppointmentStatus.Requested.Value));
    }

    [Test]
    public async Task ApproveOnConfirmation()
    {
        var (booking, links) = await RequestAppointment();

        var outcome = await Decide(links.AcceptToken, links, booking, StartIn(Language.Serbian));

        outcome.ShouldEqual(new DecisionOutcome(HttpStatusCode.NoContent, AppointmentStatus.Approved.Value, [EmailSubject.SerbianApproval], true));
    }

    /// <summary>The address names Belgrade and links to the salon, so no mail app maps it to another Višegradska.</summary>
    [TestCaseSource(typeof(ApprovalAddressSource), nameof(ApprovalAddressSource.Cases))]
    public async Task LinkApprovalToSalonInBelgrade(ApprovalAddressData approval)
    {
        var (booking, links) = await RequestAppointment(approval.Language);

        var outcome = await Decide(links.AcceptToken, links, booking, SalonAddress.LinkedAs(approval.ExpectedAddress));

        outcome.ShouldEqual(new DecisionOutcome(HttpStatusCode.NoContent, AppointmentStatus.Approved.Value, [approval.ExpectedSubject], true));
    }

    /// <summary>The start comes from the stored appointment, formatted in the client's language.</summary>
    [Test]
    public async Task RejectInStoredLanguageWithStoredStart()
    {
        var (booking, links) = await RequestAppointment(Language.English);

        var outcome = await Decide(links.RejectToken, links, booking, $"has rejected your request for {StartIn(Language.English)}");

        outcome.ShouldEqual(new DecisionOutcome(HttpStatusCode.NoContent, AppointmentStatus.Rejected.Value, [EmailSubject.EnglishRejection], true));
    }

    [Test]
    public async Task IgnoreSecondAnswer()
    {
        var (booking, links) = await RequestAppointment();
        using var accepted = await _owner.Confirm(links.AcceptToken);

        var outcome = await Decide(links.RejectToken, links, booking);

        outcome.ShouldEqual(DecisionOutcome.Answered(HttpStatusCode.Conflict, AppointmentStatus.Approved.Value));
    }

    [TestCaseSource(typeof(RefusedTokenSource), nameof(RefusedTokenSource.Cases))]
    public async Task RefuseInvalidToken(RefusedTokenData token)
    {
        var (booking, links) = await RequestAppointment();

        var outcome = await Decide(token.Token(_tokens, links), links, booking);

        outcome.ShouldEqual(DecisionOutcome.Answered(HttpStatusCode.NotFound, AppointmentStatus.Requested.Value));
    }

    [Test]
    public async Task RefuseEmptyToken()
    {
        var (booking, links) = await RequestAppointment();

        var outcome = await Decide(string.Empty, links, booking);

        outcome.ShouldEqual(DecisionOutcome.Answered(HttpStatusCode.BadRequest, AppointmentStatus.Requested.Value));
    }

    /// <summary>A failed send detaches the decision, so the request stays Requested and can be decided again.</summary>
    [Test]
    public async Task KeepRequestPendingWhenEmailFails()
    {
        var (booking, links) = await RequestAppointment(Language.Russian);
        _factory.Emails.MakeUnreachable(booking.Email);

        var outcome = await Decide(links.AcceptToken, links, booking);

        outcome.ShouldEqual(DecisionOutcome.Answered(HttpStatusCode.Conflict, AppointmentStatus.Requested.Value));
    }

    private static string[] PageAndQuery(Uri link) => [link.GetLeftPart(UriPartial.Path), link.Query];

    private static string StartIn(string language) => Day.ToDateTime(Start).ToString("g", new CultureInfo(language));

    private async Task<(OnlineBooking Booking, OwnerDecisionLinks Links)> RequestAppointment(string language = Language.Serbian)
    {
        var booking = OnlineBooking.On(Day, Start);
        var appointmentId = await _site.Request(booking, language);
        return (booking, await _owner.LinksFor(appointmentId));
    }

    private async Task<PreviewOutcome> Preview(OwnerDecisionLinks links)
    {
        using var response = await _owner.Preview(links.AcceptToken);
        var preview = await response.Content.ReadFromJsonAsync<PreviewBody>(TestContext.CurrentContext.CancellationToken);
        return new PreviewOutcome(response.StatusCode, preview, (await _stored.ById(links.AppointmentId))?.Status.Id);
    }

    private async Task<DecisionOutcome> Decide(string token, OwnerDecisionLinks links, OnlineBooking booking, string? mention = null)
    {
        var mark = _factory.Emails.Mark();
        using var response = await _owner.Confirm(token);
        var newEmails = _factory.Emails.DeliveredToSince(mark, booking.Email);
        return new DecisionOutcome(response.StatusCode, (await _stored.ById(links.AppointmentId))?.Status.Id,
            [.. newEmails.Select(email => email.Subject)],
            mention is null ? null : newEmails.Any(email => email.Content.Contains(mention, StringComparison.Ordinal)));
    }
}
