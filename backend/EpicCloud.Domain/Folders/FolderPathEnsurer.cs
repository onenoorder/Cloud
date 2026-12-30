using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Folders;

/// <summary>
/// Get-or-create of a folder path in one transaction. Directories created on disk are removed again when the
/// walk or the commit fails.
/// </summary>
internal sealed class FolderPathEnsurer(
    StorageApprovalGuard approval,
    OwnedResourceFinder finder,
    StorageLocationResolver locations,
    FolderDepthGuard depth,
    FolderPathWalker walker,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task<Folder> EnsureAsync(Guid ownerId, Guid parentId, FolderPath path, CancellationToken cancellationToken)
    {
        await approval.EnsureAsync(ownerId, cancellationToken);
        Folder parent = await finder.GetFolderAsync(ownerId, parentId, cancellationToken);
        StorageLocation location = await locations.OfFolderAsync(ownerId, parentId, cancellationToken);
        depth.EnsureWithin(location, path);
        return await RunAsync(new PathWalk(ownerId, path, []), new PathCursor(parent, location), cancellationToken);
    }

    private async Task<Folder> RunAsync(PathWalk walk, PathCursor start, CancellationToken cancellationToken)
    {
        Folder result = start.Folder;
        await transactions.ExecuteAsync(async () => result = await GuardedWalkAsync(walk, start, cancellationToken), () => RemoveCreatedAsync(walk), cancellationToken);
        return result;
    }

    private async Task<Folder> GuardedWalkAsync(PathWalk walk, PathCursor start, CancellationToken cancellationToken)
    {
        Folder folder;
        try { folder = await walker.WalkAsync(walk, start, cancellationToken); }
        catch { await RemoveCreatedAsync(walk); throw; }
        return folder;
    }

    private async Task RemoveCreatedAsync(PathWalk walk)
    {
        try { await DeleteTopMostAsync(walk); }
        catch (EpicCloudException)
        {
            // Best effort: the original failure is the error to report.
        }
    }

    private Task DeleteTopMostAsync(PathWalk walk) =>
        walk.Created.Count == 0 ? Task.CompletedTask : storage.DeleteFolderAsync(walk.Created[0], CancellationToken.None);
}
