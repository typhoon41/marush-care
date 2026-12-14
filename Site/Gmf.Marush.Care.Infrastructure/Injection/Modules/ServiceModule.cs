using Autofac;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Infrastructure.Services;
using Gmf.Marush.Care.Infrastructure.Services.Decisions;
using Gmf.Marush.Care.Services.Domain;
using Gmf.Marush.Care.Services.Domain.Appointment;
using Gmf.Marush.Care.Services.Domain.Calendar;
using GMForce.Bricks.Initialization;
using GMForce.Bricks.Initialization.Injection;
using GMForce.Bricks.Persistence.Handlers;
using GMForce.Emails.Clients;
using GMForce.Emails.Contracts;

namespace Gmf.Marush.Care.Infrastructure.Injection.Modules;

public class ServiceModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        _ = builder.RegisterInstance(TimeProvider.System).As<TimeProvider>();
        _ = builder.Register(context => new CultureResolver(["sr", "en", "ru"])).InstancePerLifetimeScope();
        builder.RegisterSelfLifetimeScope<AuditEventsHandler>();
        builder.RegisterSelfLifetimeScope<AppointmentDecisionLinks>();
        _ = builder.Register(MailTokenProvider).As<IOAuthTokenProvider>().SingleInstance();
        builder.DefaultInterfaceRegistration<AppointmentNotificationService>();
        builder.DefaultInterfaceRegistration<Service>();
        builder.DefaultInterfaceRegistration<UserService>();
        builder.DefaultInterfaceRegistration<CalendarService>();
    }

    /// <summary>Gmail when no Entra tenant is configured (the test environment), Exchange Online otherwise.</summary>
    private static IOAuthTokenProvider MailTokenProvider(IComponentContext context)
    {
        var settings = context.Resolve<MailApplicationSettings>();
        return settings.UsesGoogle
            ? new GoogleTokenProvider(settings.ToGoogle(), context.Resolve<IHttpClientFactory>(), context.Resolve<TimeProvider>())
            : new MicrosoftEntraTokenProvider(settings);
    }
}
