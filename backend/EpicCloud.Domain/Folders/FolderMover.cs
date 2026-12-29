using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed class FolderMover(
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    FolderSubtreeGuard subtreeGuard,
    StorageLocationResolver locations,
    IFolderGateway folders,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task<Folder> MoveAsync(Guid ownerId, Guid folderId, Guid newParentId, CancellationToken cancellationToken)
    {
        FolderMove move = await PlanAsync(ownerId, folderId, newParentId, cancellationToken);
        move.Folder.MoveTo(newParentId);
        await names.EnsureAvailableForFolderAsync(move.Folder, newParentId, move.Folder.Name, cancellationToken);
        return await PersistAsync(move, cancellationToken);
    }

    private async Task<FolderMove> PlanAsync(Guid ownerId, Guid folderId, Guid newParentId, CancellationToken cancellationToken)
    {
        Folder folder = await finder.GetFolderAsync(ownerId, folderId, cancellationToken);
        await subtreeGuard.EnsureMoveAllowedAsync(folder, newParentId, cancellationToken);
        StorageLocation source = await locations.OfFolderAsync(ownerId, folderId, cancellationToken);
        StorageLocation target = await locations.OfFolderAsync(ownerId, newParentId, cancellationToken);
        return new FolderMove(folder, source, target);
    }

    private async Task<Folder> PersistAsync(FolderMove move, CancellationToken cancellationToken)
    {
        StorageLocation moved = StorageLocations.Child(move.TargetParent, move.Folder.Name.Value);
        await transactions.ExecuteAsync(() => ApplyAsync(move, cancellationToken), () => storage.MoveFolderAsync(moved, StorageLocations.Parent(move.Source), CancellationToken.None), cancellationToken);
        return move.Folder;
    }

    private async Task ApplyAsync(FolderMove move, CancellationToken cancellationToken)
    {
        await folders.UpdateAsync(move.Folder, cancellationToken);
        await storage.MoveFolderAsync(move.Source, move.TargetParent, cancellationToken);
    }
}
