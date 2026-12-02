using System.Collections.Concurrent;
using Gmf.DDD.Common.Contracts;
using Gmf.Marush.Care.Domain.Events.User;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>Every domain event that reached the background handler, which happens only after a successful commit.</summary>
public sealed class PublishedEventLog
{
    private readonly ConcurrentQueue<IDomainEvent> _events = new();

    public IReadOnlyList<IDomainEvent> All => [.. _events];

    public void Record(IDomainEvent domainEvent) => _events.Enqueue(domainEvent);

    public int Count<TEvent>() where TEvent : IDomainEvent => All.OfType<TEvent>().Count();

    public async Task<TEvent> WaitFor<TEvent>(Func<TEvent, bool> matches) where TEvent : class, IDomainEvent =>
        await Polling.Until(() => All.OfType<TEvent>().FirstOrDefault(matches), $"a published {typeof(TEvent).Name}");

    public async Task<UserAuthenticated> WaitForLoginOf(string username) =>
        await WaitFor<UserAuthenticated>(published => published.Details()[0] == username);

    public async Task<UserAuthenticationFailure> WaitForFailedLoginOf(string username) =>
        await WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == username);
}
