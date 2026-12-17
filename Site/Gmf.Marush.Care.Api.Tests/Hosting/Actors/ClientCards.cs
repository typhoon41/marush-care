using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>Client records created through api/customer; the API answers 201 without an id, so the id is read back by email.</summary>
public sealed class ClientCards(MarushApiFactory factory)
{
    public async Task<Guid> Create(MarushApiClient staff, CustomerCardBody card)
    {
        ArgumentNullException.ThrowIfNull(staff);
        ArgumentNullException.ThrowIfNull(card);
        using var response = await staff.Post(ApiRoute.Customer, card);
        _ = response.EnsureSuccessStatusCode();
        return await IdFor(card.Email);
    }

    public async Task<Guid> IdFor(string email) =>
        await factory.QueryDatabase(async context => await context.Set<CustomerEmailDto>()
            .Where(row => row.Email == email)
            .Select(row => row.CustomerId)
            .SingleAsync(TestContext.CurrentContext.CancellationToken));

    public async Task<IReadOnlyList<Guid>> AllIdsFor(string email) =>
        await factory.QueryDatabase(async context => await context.Set<CustomerEmailDto>()
            .Where(row => row.Email == email)
            .Select(row => row.CustomerId)
            .ToListAsync(TestContext.CurrentContext.CancellationToken));

    public async Task<IReadOnlyList<Guid>> AllIdsForPhone(string phone) =>
        await factory.QueryDatabase(async context => await context.Set<CustomerPhoneDto>()
            .Where(row => row.PhoneNumber == phone)
            .Select(row => row.CustomerId)
            .ToListAsync(TestContext.CurrentContext.CancellationToken));

    public async Task<CustomerDto?> Stored(Guid id) =>
        await factory.QueryDatabase(async context => await context.Set<CustomerDto>()
            .AsNoTracking()
            .Include(customer => customer.Phones)
            .Include(customer => customer.Emails)
            .SingleOrDefaultAsync(customer => customer.Id == id, TestContext.CurrentContext.CancellationToken));
}
