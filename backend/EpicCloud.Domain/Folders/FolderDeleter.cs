using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed class FolderDeleter(
    OwnedResourceFinder finder,
    StorageLocationResolver locations,
    IFolderGateway folders,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task DeleteAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken)
    {
        Folder folder = await finder.GetFolderAsync(ownerId, folderId, cancellationToken);
        folder.EnsureDeletable();
        StorageLocation location = await locations.OfFolderAsync(ownerId, folderId, cancellationToken);
        await transactions.ExecuteAsync(() => ApplyAsync(folder.Id, location, ownerId, cancellationToken), cancellationToken);
    }

    private async Task ApplyAsync(Guid folderId, StorageLocation location, Guid ownerId, CancellationToken cancellationToken)
    {
        await folders.DeleteAsync(ownerId, folderId, cancellationToken);
        await storage.DeleteFolderAsync(location, cancellationToken);
    }
}
