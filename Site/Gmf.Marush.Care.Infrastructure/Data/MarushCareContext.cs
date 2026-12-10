using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using GMForce.NDDD.Contracts;
using GMForce.Bricks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data;

[ExcludeFromCodeCoverage]
public class MarushCareContext(IDispatchEvents eventsDispatcher,
    IStoreEvents eventsStore, DbContextOptions options) : BaseDbContext(eventsDispatcher, eventsStore, options)
{
    protected override Assembly CurrentAssembly => typeof(MarushCareContext).Assembly;
}
