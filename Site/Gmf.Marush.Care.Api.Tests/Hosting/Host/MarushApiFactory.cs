using Autofac;
using GMForce.NDDD.Contracts;
using GMForce.Emails.Contracts;
using Gmf.Marush.Care.Api.Services;
using Gmf.Marush.Care.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>
/// Hosts the real API (Program, ApiRunner, Autofac modules, filters, validators) in memory. Only the edges change:
/// SQL Server becomes an EF Core InMemory database private to this factory, emails go to EmailClientStub's pickup
/// directory (a temporary folder) and are recorded on the way, the Node.js SSR process is not started, and published
/// domain events are recorded on their way to the real handler. The environment is "Test", the name the test
/// deployment uses, so captcha is skipped (it runs only in Production). Configuration: appsettings.Test.json.
/// </summary>
public sealed class MarushApiFactory : WebApplicationFactory<Program>
{
    public const string EnvironmentName = "Test";
    public const string OwnerAddress = "owner@marush.test";
    public const string DeveloperAddress = "developer@marush.test";

    private readonly string _databaseName = $"marush-api-tests-{Guid.NewGuid():N}";
    private readonly string _pickupDirectory = Path.Combine(Path.GetTempPath(), "marush-api-tests", Guid.NewGuid().ToString("N"));
    private readonly TimeProvider _clock;

    public MarushApiFactory() : this(TimeProvider.System)
    {
    }

    /// <summary>A host whose injected clock reads the given time; code still reading DateTime directly is unaffected.</summary>
    public MarushApiFactory(TimeProvider clock) => _clock = clock;

    public EmailOutbox Emails { get; } = new();

    public PublishedEventLog PublishedEvents { get; } = new();

    /// <summary>Configuration this host overrides on top of appsettings.Test.json, set before the host first starts.</summary>
    public IReadOnlyDictionary<string, string> Settings { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// A client calling over HTTPS, as production is served: the pipeline ends with UseHttpsRedirection, which an
    /// unmatched HTTP request would reach.
    /// </summary>
    public MarushApiClient CreateApiClient(string language = Language.Serbian) => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    }), language);

    /// <summary>Why this host refuses to start, or an empty text when it starts.</summary>
    public string StartupFailure()
    {
        try
        {
            using var client = CreateClient();
            return string.Empty;
        }
        catch (InvalidOperationException failure)
        {
            return failure.GetBaseException().Message;
        }
    }

    /// <summary>What the host's container resolves for a service, for wiring that no request reveals.</summary>
    public T Service<T>() where T : notnull => Services.GetRequiredService<T>();

    public string Setting(string key) =>
        Services.GetRequiredService<IConfiguration>()[key] ?? throw new InvalidOperationException($"{key} is not configured.");

    public async Task<T> QueryDatabase<T>(Func<MarushCareContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<MarushCareContext>());
    }

    public async Task ChangeDatabase(Func<MarushCareContext, Task> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MarushCareContext>();
        await change(context);
        _ = await context.SaveChangesAsync(TestContext.CurrentContext.CancellationToken);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        _ = builder.UseEnvironment(EnvironmentName);
        _ = builder.UseContentRoot(Directory.GetCurrentDirectory());
        _ = builder.UseSetting("Smtp:PickupDirectoryLocation", _pickupDirectory);
        foreach (var (key, value) in Settings)
        {
            _ = builder.UseSetting(key, value);
        }

        _ = builder.ConfigureTestServices(ReplaceExternalServices);
    }

    /// <summary>
    /// ConfigureTestContainer is ignored under minimal hosting, so Autofac changes go through ConfigureContainer, which
    /// runs after Program's own. The InMemory database seeds the four AppointmentStatus rows on EnsureCreated.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        _ = builder.ConfigureContainer<ContainerBuilder>((_, container) => RecordOutgoingTraffic(container));
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        _ = scope.ServiceProvider.GetRequiredService<MarushCareContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_pickupDirectory))
        {
            Directory.Delete(_pickupDirectory, true);
        }
    }

    /// <summary>Swaps SQL Server for InMemory and drops the Node.js SSR server Program.cs starts outside Development.</summary>
    private void ReplaceExternalServices(IServiceCollection services)
    {
        var sqlServerRegistrations = services
            .Where(descriptor => descriptor.ServiceType == typeof(DbContextOptions<MarushCareContext>)
                                 || descriptor.ServiceType == typeof(DbContextOptions)
                                 || descriptor.ServiceType == typeof(IDbContextOptionsConfiguration<MarushCareContext>));
        var nodeJsSsrRunner = services.Where(descriptor => descriptor.ImplementationType == typeof(NodeJsRunnerService));
        foreach (var registration in sqlServerRegistrations.Concat(nodeJsSsrRunner).ToList())
        {
            _ = services.Remove(registration);
        }

        _ = services.AddDbContext<MarushCareContext>(options => options.UseInMemoryDatabase(_databaseName));
    }

    private void RecordOutgoingTraffic(ContainerBuilder container)
    {
        _ = container.RegisterInstance(_clock).As<TimeProvider>();
        _ = container.RegisterInstance(Emails).AsSelf();
        _ = container.RegisterInstance(PublishedEvents).AsSelf();
        container.RegisterDecorator<RecordingEmailClient, IEmailClient>();
        container.RegisterDecorator<RecordingDomainEventsHandler, IHandleDomainEvents>();
    }
}
