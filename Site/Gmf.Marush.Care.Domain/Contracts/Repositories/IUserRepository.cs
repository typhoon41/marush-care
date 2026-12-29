using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface IUserRepository
{
    Task Create(User user, CancellationToken cancellationToken);
    Task<ExistingUser?> FindUserBy(string username, CancellationToken cancellationToken);
    Task AuditAuthenticationOf(ExistingUser user, UserRequestDetails userDetails, CancellationToken cancellationToken);
}
