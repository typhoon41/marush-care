using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface ICustomerModificationRepository
{
    Task Store(CustomerDetails customer, Guid userId);

    /// <summary>Adds a new customer and returns the id it will be saved with.</summary>
    Task<Guid> Add(CustomerDetails customer, Guid userId);
    Task<bool> Delete(Guid id);
}
