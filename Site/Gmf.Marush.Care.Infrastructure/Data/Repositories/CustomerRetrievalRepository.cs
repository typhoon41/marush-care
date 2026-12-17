using GMForce.NDDD.Contracts;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class CustomerRetrievalRepository(DbContext context) : ICustomerRetrievalRepository
{
    private readonly DbSet<CustomerDto> _customers = context.Set<CustomerDto>();

    // A client created on the calendar has no email yet, so its phone alone identifies it.
    public Customer? FindCustomerBy(string email, string phone)
    {
        var withPhone = _customers
            .Include(customer => customer.Emails)
            .Include(customer => customer.Phones)
            .Where(customer => customer.Phones.Any(customerPhone => customerPhone.PhoneNumber == phone));
        var entity = withPhone.FirstOrDefault(customer => customer.Emails.Any(customerEmail => customerEmail.Email == email))
            ?? withPhone.FirstOrDefault(customer => !customer.Emails.Any());
        return entity?.MapToCustomer();
    }

    public async Task<(IEnumerable<Customer> Results, int TotalCount)> GetAll(string? byFullName, IPaginateRequest request)
    {
        IQueryable<CustomerDto> entities = _customers.Include(customer => customer.Phones).Include(customer => customer.Emails)
                .Include(customer => customer.Properties);

        if (!string.IsNullOrWhiteSpace(byFullName))
        {
            entities = entities.Where(customer => customer.Name.Contains(byFullName) || customer.Surname.Contains(byFullName)
                || (customer.Name + " " + customer.Surname).Contains(byFullName));
        }

        var orderedResult = request is { SortBy: "FullName", DescendingSort: true }
            ? entities.OrderByDescending(customer => customer.Name).ThenByDescending(customer => customer.Surname)
            : entities.OrderBy(customer => customer.Name).ThenBy(customer => customer.Surname);

        var paginatedResult = await orderedResult
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return (paginatedResult.Select(dto => dto.MapToCustomer()), entities.Count());
    }

    // SQL Server's collation makes the comparison ignore case, as the client search does.
    public async Task<IReadOnlyList<Customer>> FindByFullName(string fullName)
    {
        var matches = await _customers
            .Include(customer => customer.Phones)
            .Include(customer => customer.Emails)
            .Where(customer => customer.Name + " " + customer.Surname == fullName)
            .OrderBy(customer => customer.Name).ThenBy(customer => customer.Surname)
            .ToListAsync();
        return [.. matches.Select(match => match.MapToCustomer())];
    }

    public async Task<CustomerDetails?> GetById(Guid id)
    {
        var customerFound = await _customers
            .Include(customer => customer.Emails)
            .Include(customer => customer.Phones)
            .Include(customer => customer.Properties)
            .Include(customer => customer.Appointments)
            .ThenInclude(appointment => appointment.Status)
            .AsSplitQuery()
            .SingleOrDefaultAsync(customer => customer.Id == id);
        return customerFound?.MapToDetails();
    }
}
