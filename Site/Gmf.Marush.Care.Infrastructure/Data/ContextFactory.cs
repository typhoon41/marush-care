using GMForce.Bricks.Persistence.Dispatchers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Gmf.Marush.Care.Infrastructure.Data;
/// <summary>
/// Builds the context for the EF tools and the deployed migration bundle. The deployment passes the connection string as
/// the ConnectionStrings__Database environment variable, never on the command line, where process listings show it.
/// </summary>
public class ContextFactory : IDesignTimeDbContextFactory<MarushCareContext>
{
    public ContextFactory()
    {
    }

    public MarushCareContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<MarushCareContext>();
        _ = optionsBuilder.UseSqlServer(configuration.GetConnectionString("Database")!);

        return new MarushCareContext(new NoEventsDispatcher(), new EventsStore(new NoEventsDispatcher()), optionsBuilder.Options);
    }
}
