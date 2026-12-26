using GMForce.NDDD.Contracts;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface ICustomerRetrievalRepository
{
    Task<Customer?> FindCustomerBy(string email, string phone, CancellationToken cancellationToken);
    Task<(IEnumerable<Customer> Results, int TotalCount)> GetAll(string? byFullName, IPaginateRequest request, CancellationToken cancellationToken);
    Task<CustomerDetails?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Customer>> FindByFullName(string fullName, CancellationToken cancellationToken);
}
