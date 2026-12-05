using Gmf.DDD.Common.Contracts;
using Gmf.Marush.Care.Services.Models;

namespace Gmf.Marush.Care.Services.Events;

/// <summary>An online request was saved: the owner and the customer are emailed once it is committed.</summary>
public class AppointmentRequested(Guid appointmentId, string customerEmail, string language, NotificationDetails notifications) : IDomainEvent
{
    public string Name => nameof(AppointmentRequested);
    public dynamic Data => AppointmentId;

    public Guid AppointmentId { get; } = appointmentId;
    public string CustomerEmail { get; } = customerEmail;
    public string Language { get; } = language;
    public NotificationDetails Notifications { get; } = notifications;
}
