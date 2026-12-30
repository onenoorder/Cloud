using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed class FolderCreator(
    StorageApprovalGuard approval,
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    StorageLocationResolver locations,
    IFolderGateway folders,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task<Folder> CreateAsync(Guid ownerId, Guid parentId, ItemName name, CancellationToken cancellationToken)
    {
        await approval.EnsureAsync(ownerId, cancellationToken);
        await finder.GetFolderAsync(ownerId, parentId, cancellationToken);
        await names.EnsureAvailableForNewAsync(ownerId, parentId, name, cancellationToken);
        StorageLocation location = StorageLocations.Child(await locations.OfFolderAsync(ownerId, parentId, cancellationToken), name.Value);
        return await PersistAsync(Folder.CreateChild(ownerId, parentId, name), location, cancellationToken);
    }

    private async Task<Folder> PersistAsync(Folder folder, StorageLocation location, CancellationToken cancellationToken)
    {
        await transactions.ExecuteAsync(() => ApplyAsync(folder, location, cancellationToken), () => storage.DeleteFolderAsync(location, CancellationToken.None), cancellationToken);
        return folder;
    }

    private async Task ApplyAsync(Folder folder, StorageLocation location, CancellationToken cancellationToken)
    {
        await folders.AddAsync(folder, cancellationToken);
        await storage.CreateFolderAsync(location, cancellationToken);
    }
}
