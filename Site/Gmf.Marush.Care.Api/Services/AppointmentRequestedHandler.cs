using System.Diagnostics.CodeAnalysis;
using Gmf.DDD.Common.Contracts;
using Gmf.Mail.Common.Contracts;
using Gmf.Mail.Common.Models;
using Gmf.Marush.Care.Services.Events;
using Gmf.Net.Core.Common.Initialization;

namespace Gmf.Marush.Care.Api.Services;

/// <summary>Emails the owner, then the customer, about a committed request. A failed email is logged; the booking stays.</summary>
[SuppressMessage("Maintainability", "CA1515:Consider making public types internal",
    Justification = "Has to be public due to reachability through DI")]
public class AppointmentRequestedHandler(ISendEmailTemplate emailService, SmtpSettings smtpSettings,
    CultureResolver cultureResolver, ILogger<AppointmentRequestedHandler> logger) : IHandleDomainEvents
{
    private const string OwnerTitle = "Marush: Space of Care - zahtev za zakazivanje termina";

    public async Task Handle(IDomainEvent notification, CancellationToken cancellationToken = default)
    {
        if (notification is not AppointmentRequested requested)
        {
            return;
        }

        cultureResolver.SetCulture(requested.Language);
        await Send(requested, "owner", smtpSettings.Username, requested.Notifications.SecondaryTemplate, OwnerTitle);
        await Send(requested, "customer", requested.CustomerEmail, requested.Notifications.PrimaryTemplate,
            requested.Notifications.PrimaryTitle);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "A failed email must not stop the other one; the failure is logged as an error.")]
    private async Task Send(AppointmentRequested requested, string recipient, string address, BaseEmailTemplate template, string title)
    {
        try
        {
            await emailService.Send(address, template, title);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Appointment {AppointmentId} is saved, but its {Recipient} email failed",
                requested.AppointmentId, recipient);
        }
    }
}
