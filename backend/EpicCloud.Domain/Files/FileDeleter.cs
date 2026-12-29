using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Files;

internal sealed class FileDeleter(
    OwnedResourceFinder finder,
    StorageLocationResolver locations,
    IFileGateway files,
    IFileStorageGateway storage,
    DomainTransactionRunner transactions)
{
    public async Task DeleteAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken)
    {
        FileItem file = await finder.GetFileAsync(ownerId, fileId, cancellationToken);
        StorageLocation folder = await locations.OfFolderAsync(ownerId, file.FolderId, cancellationToken);
        await transactions.ExecuteAsync(() => ApplyAsync(file, folder, cancellationToken), cancellationToken);
    }

    private async Task ApplyAsync(FileItem file, StorageLocation folder, CancellationToken cancellationToken)
    {
        await files.DeleteAsync(file.OwnerId, file.Id, cancellationToken);
        await storage.DeleteFileAsync(folder, file.Name.Value, cancellationToken);
    }
}
