using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Gmf.Marush.Care.Api.Initialization;
using Gmf.Marush.Care.Api.Models;
using Gmf.Marush.Care.Api.Models.Templates;
using Gmf.Marush.Care.Api.Resources;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Infrastructure.Services.Decisions;
using Gmf.Marush.Care.Services.Application.Contracts;
using Gmf.Marush.Care.Services.Models;
using GMForce.Bricks.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gmf.Marush.Care.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
[Consumes("application/json")]
public class AppointmentController(IAppointmentService appointmentService, ContactSettings contactSettings,
    INotifyAboutAppointments notificationService, AppointmentDecisionLinks decisionLinks) : ControllerBase
{
    private readonly IAppointmentService _appointmentService = appointmentService;
    private readonly INotifyAboutAppointments _notificationService = notificationService;

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy.Booking)]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Post([FromBody][Required] AppointmentRequest data, CancellationToken cancellationToken)
    {
        var appointmentId = await _appointmentService.Schedule(data.Customer, data.Period(), data.Selection, cancellationToken);
        var notificationDetails = new NotificationDetails
        {
            PrimaryTemplate = CustomerTemplateFrom(data),
            PrimaryTitle = Labels.AppointmentSubmitedTitle,
            SecondaryTemplate = OwnerTemplateFrom(data, appointmentId)
        };
        _notificationService.NotifyAboutRequest(appointmentId, data.Customer, notificationDetails);
        return Ok();
    }

    /// <summary>A POST, not a GET, so the token stays out of the request line and every log that records it.</summary>
    [HttpPost("decision/preview")]
    [EnableRateLimiting(RateLimitPolicy.Decision)]
    [ProducesResponseType<DecisionPreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public IActionResult PreviewDecision([FromBody][Required] DecisionRequest data) =>
        decisionLinks.Read(data.Token) is { } decision ? Ok(DecisionPreview.Of(decision)) : NotFound();

    [HttpPost("decision")]
    [EnableRateLimiting(RateLimitPolicy.Decision)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Decide([FromBody][Required] DecisionRequest data)
    {
        if (decisionLinks.Read(data.Token) is not { } decision)
        {
            return NotFound();
        }

        var decided = await _notificationService.SendDecisionNotification(decision.Accepted, decision.AppointmentId, DecisionDetails);
        return decided ? NoContent() : Conflict();
    }

    private NotificationDetails DecisionDetails(DateTimeOffset start)
    {
        var date = SalonTimeZone.WallClock(start).ToString("g", CultureInfo.CurrentCulture);
        return new()
        {
            PrimaryTemplate = new AppointmentConfirmationTemplate(contactSettings.PhoneNumber, date),
            PrimaryTitle = Labels.AppointmentAcceptedTitle,
            SecondaryTemplate = new AppointmentRejectionTemplate(contactSettings.PhoneNumber, date),
            SecondaryTitle = Labels.AppointmentRejectedTitle
        };
    }

    private AppointmentRequestTemplate OwnerTemplateFrom(AppointmentRequest data, Guid appointmentId)
    {
        var start = data.Period().StartDate;
        return new(data, decisionLinks.LinkFor(appointmentId, true, start), decisionLinks.LinkFor(appointmentId, false, start), data.Phone, appointmentId);
    }

    private AppointmentSubmittedTemplate CustomerTemplateFrom(AppointmentRequest data) => new(data, contactSettings.PhoneNumber);
}
