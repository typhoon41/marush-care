using System.Globalization;
using GMForce.NDDD.Contracts;
using Gmf.Mail.Common.Contracts;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Services.Application.Contracts;
using Gmf.Marush.Care.Services.Events;
using Gmf.Marush.Care.Services.Models;
using Gmf.Net.Core.Common.Initialization;
using Microsoft.Extensions.Logging;

namespace Gmf.Marush.Care.Infrastructure.Services;

public class AppointmentNotificationService(IAppointmentRepository appointmentRepository, CultureResolver cultureResolver,
    ISendEmailTemplate emailService, IStoreEvents integrationEvents, ILogger<AppointmentNotificationService> logger) : INotifyAboutAppointments
{
    private readonly IAppointmentRepository _appointmentRepository = appointmentRepository;
    private readonly CultureResolver _cultureResolver = cultureResolver;
    private readonly ISendEmailTemplate _emailService = emailService;
    private readonly ILogger<AppointmentNotificationService> _logger = logger;

    /// <summary>The emails go out only after the booking is committed, so the owner never gets links to an unsaved request.</summary>
    public void NotifyAboutRequest(Guid appointmentId, Customer customer, NotificationDetails notificationDetails) =>
        integrationEvents.Add(new AppointmentRequested(appointmentId, customer.Email,
            CultureInfo.CurrentCulture.TwoLetterISOLanguageName, notificationDetails));

    /// <summary>The emails take the start from the stored appointment, formatted in the customer's language.</summary>
    public async Task<bool> SendDecisionNotification(bool decision, Guid appointmentId, Func<DateTimeOffset, NotificationDetails> getNotificationDetails)
    {
        try
        {
            var appointment = _appointmentRepository.Make(new AppointmentDecision(appointmentId, decision));

            if (!appointment.HasValue)
            {
                return false;
            }

            _cultureResolver.SetCulture(appointment.Value.Language);
            var notificationDetails = getNotificationDetails(appointment.Value.Start);
            var template = decision ? notificationDetails.PrimaryTemplate : notificationDetails.SecondaryTemplate;
            var title = decision ? notificationDetails.PrimaryTitle : notificationDetails.SecondaryTitle;
            await _emailService.Send(appointment.Value.Email, template, title);
            return true;
        }
        catch (Exception e)
        {
            _appointmentRepository.DetachAll();
            _logger.LogError(e, "Failure while trying to send decision notification");
            return false;
        }
    }
}
