using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Users;

/// <summary>Grants or revokes storage access; a revoke also removes the open upload sessions and part files.</summary>
internal sealed class StorageAccessSetter(
    OwnedResourceFinder finder,
    IUserGateway users,
    IFileGateway files,
    ISessionGateway sessions,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task<UserUsage> SetAsync(Guid userId, bool approved, CancellationToken cancellationToken)
    {
        User user = await finder.GetUserAsync(userId, cancellationToken);
        user.SetStorageApproved(approved);
        await transactions.ExecuteAsync(() => ApplyAsync(user, cancellationToken), cancellationToken);
        return new UserUsage(user, await files.SumSizeAsync(userId, cancellationToken));
    }

    private async Task ApplyAsync(User user, CancellationToken cancellationToken)
    {
        await users.UpdateAsync(user, cancellationToken);
        await DiscardOpenUploadsWhenRevokedAsync(user, cancellationToken);
    }

    private async Task DiscardOpenUploadsWhenRevokedAsync(User user, CancellationToken cancellationToken)
    {
        if (!user.StorageApproved)
        {
            await DiscardOpenUploadsAsync(user.Id, cancellationToken);
        }
    }

    private async Task DiscardOpenUploadsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Guid sessionId in await sessions.ListIdsByOwnerAsync(userId, cancellationToken))
        {
            await DiscardAsync(userId, sessionId, cancellationToken);
        }
    }

    private async Task DiscardAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await sessions.DeleteAsync(userId, sessionId, cancellationToken);
        await storage.DiscardUploadAsync(sessionId, cancellationToken);
    }
}
