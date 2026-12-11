using Autofac;
using Gmf.Marush.Care.Infrastructure.Services;
using Gmf.Marush.Care.Infrastructure.Services.Decisions;
using Gmf.Marush.Care.Services.Domain;
using Gmf.Marush.Care.Services.Domain.Appointment;
using Gmf.Marush.Care.Services.Domain.Calendar;
using Gmf.Net.Core.Common.Initialization;
using Gmf.Net.Core.Common.Initialization.Injection;
using Gmf.Net.Core.Common.Persistence.Handlers;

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
        builder.DefaultInterfaceRegistration<AppointmentNotificationService>();
        builder.DefaultInterfaceRegistration<Service>();
        builder.DefaultInterfaceRegistration<UserService>();
        builder.DefaultInterfaceRegistration<CalendarService>();
    }
}
