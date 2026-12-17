using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Api.Models.Customers;

public class CustomerListItemDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;

    public static CustomerListItemDto From(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        return new() { Id = customer.Id, ContactNumber = customer.Phone, FullName = customer.FullName };
    }
}
