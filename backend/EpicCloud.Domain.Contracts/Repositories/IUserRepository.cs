using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Repositories;

/// <summary>Not-found and other rule violations are thrown as EpicCloudException subtypes.</summary>
public interface IUserRepository
{
    /// <summary>Creates user, root folder record and the physical root directory; Conflict if the name exists.</summary>
    Task<User> RegisterAsync(UserName userName, string passwordHash, CancellationToken cancellationToken);

    Task<User?> FindByUserNameAsync(UserName userName, CancellationToken cancellationToken);

    Task<User> GetByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task UpdateAsync(User user, CancellationToken cancellationToken);

    Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);

    Task UpdateRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken);

    Task RevokeAllRefreshTokensAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates the admin account without root folder; Conflict if the name exists.</summary>
    Task<User> RegisterAdminAsync(UserName userName, string passwordHash, CancellationToken cancellationToken);

    Task<User?> FindAdminAsync(CancellationToken cancellationToken);

    /// <summary>All non-admin users with their used bytes.</summary>
    Task<IReadOnlyList<UserUsage>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Revoking (approved = false) also removes the user's open upload sessions and part files.</summary>
    Task<UserUsage> SetStorageAccessAsync(Guid userId, bool approved, CancellationToken cancellationToken);

    /// <summary>Sets the storage quota; ValidationException when negative, PermissionDenied for the admin.</summary>
    Task<UserUsage> SetQuotaAsync(Guid userId, long quotaBytes, CancellationToken cancellationToken);

    /// <summary>Removes the user with all data in the database and on disk; PermissionDenied for the admin.</summary>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken);
}
