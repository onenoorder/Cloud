using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed class FolderRenamer(
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    StorageLocationResolver locations,
    IFolderGateway folders,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task<Folder> RenameAsync(Guid ownerId, Guid folderId, ItemName newName, CancellationToken cancellationToken)
    {
        Folder folder = await finder.GetFolderAsync(ownerId, folderId, cancellationToken);
        StorageLocation location = await locations.OfFolderAsync(ownerId, folderId, cancellationToken);
        folder.Rename(newName);
        await names.EnsureAvailableForFolderAsync(folder, folder.ParentId.GetValueOrDefault(), newName, cancellationToken);
        return await PersistAsync(folder, location, cancellationToken);
    }

    private async Task<Folder> PersistAsync(Folder folder, StorageLocation oldLocation, CancellationToken cancellationToken)
    {
        StorageLocation renamed = StorageLocations.Renamed(oldLocation, folder.Name.Value);
        string oldName = StorageLocations.NameOf(oldLocation);
        await transactions.ExecuteAsync(() => ApplyAsync(folder, oldLocation, cancellationToken), () => storage.RenameFolderAsync(renamed, oldName, CancellationToken.None), cancellationToken);
        return folder;
    }

    private async Task ApplyAsync(Folder folder, StorageLocation oldLocation, CancellationToken cancellationToken)
    {
        await folders.UpdateAsync(folder, cancellationToken);
        await storage.RenameFolderAsync(oldLocation, folder.Name.Value, cancellationToken);
    }
}
