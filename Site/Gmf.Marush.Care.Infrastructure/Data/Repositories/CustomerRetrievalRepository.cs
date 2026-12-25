using System.Linq.Expressions;
using GMForce.NDDD.Contracts;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Gmf.Marush.Care.Infrastructure.Data.Projections;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class CustomerRetrievalRepository(DbContext context) : ICustomerRetrievalRepository
{
    // The first email and phone in key order, the same ones a loaded client gives in MapToCustomer.
    private static readonly Expression<Func<CustomerDto, Customer>> ToCustomer = customer => new Customer(
        customer.Id, customer.Name, customer.Surname,
        customer.Emails.OrderBy(email => email.Email).Select(email => email.Email).FirstOrDefault() ?? string.Empty,
        customer.Phones.OrderBy(phone => phone.PhoneNumber).Select(phone => phone.PhoneNumber).FirstOrDefault() ?? string.Empty);

    private readonly DbSet<CustomerDto> _customers = context.Set<CustomerDto>();

    // A client created on the calendar has no email yet, so its phone alone identifies it. The client is loaded whole,
    // because ScheduleExisting books for it in the same context.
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
        IQueryable<CustomerDto> entities = _customers;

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
            .Select(ToCustomer)
            .ToListAsync();

        return (paginatedResult, await entities.CountAsync());
    }

    // SQL Server's collation makes the comparison ignore case, as the client search does.
    public async Task<IReadOnlyList<Customer>> FindByFullName(string fullName) =>
        await _customers
            .Where(customer => customer.Name + " " + customer.Surname == fullName)
            .OrderBy(customer => customer.Name).ThenBy(customer => customer.Surname)
            .Select(ToCustomer)
            .ToListAsync();

    public async Task<CustomerDetails?> GetById(Guid id)
    {
        var card = await _customers
            .AsNoTracking()
            .AsSplitQuery()
            .Where(customer => customer.Id == id)
            .Select(CustomerCardRow.Projection)
            .SingleOrDefaultAsync();
        return card?.ToDomain();
    }
}
