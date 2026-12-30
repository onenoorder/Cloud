using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Users;

/// <summary>Removes the user in the database and the user's directory and part files on disk in one transaction.</summary>
internal sealed class UserDeleter(
    OwnedResourceFinder finder,
    IUserGateway users,
    ISessionGateway sessions,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        User user = await finder.GetUserAsync(userId, cancellationToken);
        user.EnsureDeletable();
        IReadOnlyList<Guid> pending = await sessions.ListIdsByOwnerAsync(userId, cancellationToken);
        await transactions.ExecuteAsync(() => ApplyAsync(user.Id, pending, cancellationToken), cancellationToken);
    }

    private async Task ApplyAsync(Guid userId, IReadOnlyList<Guid> pending, CancellationToken cancellationToken)
    {
        await users.DeleteAsync(userId, cancellationToken);
        await storage.DeleteUserRootAsync(userId, pending, cancellationToken);
    }
}
