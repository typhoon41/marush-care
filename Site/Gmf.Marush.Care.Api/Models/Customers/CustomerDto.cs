using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Api.Models.Customers;

public class CustomerDto : NewCustomerDto
{
    public Guid Id { get; set; }

    public override CustomerDetails ToDomain() => base.ToDomain() with { Id = Id };
}
