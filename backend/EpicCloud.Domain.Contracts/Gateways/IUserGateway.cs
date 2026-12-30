using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

/// <summary>Every gateway query filters on the owner id (defense in depth).</summary>
public interface IUserGateway
{
    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<User?> FindByUserNameAsync(UserName userName, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);

    Task UpdateAsync(User user, CancellationToken cancellationToken);

    Task<User?> FindAdminAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Removes the user with refresh tokens, upload sessions, folders and files (database only).</summary>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken);
}
