using Autofac;
using GMForce.Emails.Injection.Modules;
using Gmf.Marush.Care.Api.Services;
using Gmf.Marush.Care.Infrastructure.Data;
using Gmf.Marush.Care.Infrastructure.Injection.Modules;
using GMForce.Bricks.Initialization.Injection;
using GMForce.Bricks.Initialization.Injection.Modules;
using GMForce.Bricks.Persistence.Dispatchers;
using GMForce.Bricks.Persistence.Dispatchers.Storage;

namespace Gmf.Marush.Care.Api.Initialization;

internal static class InjectionExtensions
{
    extension(ContainerBuilder builder)
    {
        internal void RegisterModules()
        {
            builder.SingleInterfaceRegistration<InMemoryStorage>();
            builder.DefaultInterfaceRegistration<InMemoryEventsDispatcher>();
            builder.DefaultInterfaceRegistration<EventsStore>();
            _ = builder.RegisterModule<FiltersModule>();
            _ = builder.RegisterModule<ConfigurationModule>();
            _ = builder.RegisterModule<OrmModule<MarushCareContext>>();
            _ = builder.RegisterModule<RepositoryModule>();
            _ = builder.RegisterModule(new OAuthEmailModule(true));
            _ = builder.RegisterModule<ServiceModule>();
            builder.RegisterSelfLifetimeScope<AppointmentRescheduledHandler>();
            builder.RegisterSelfLifetimeScope<AppointmentRequestedHandler>();
            builder.DefaultInterfaceRegistration<DomainEventsHandler>();
        }
    }
}
