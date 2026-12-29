using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

internal sealed class FileRenamer(
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    StorageLocationResolver locations,
    IFileGateway files,
    IFileStorageGateway storage,
    IClock clock,
    DomainTransactionRunner transactions)
{
    public async Task<FileItem> RenameAsync(Guid ownerId, Guid fileId, ItemName newName, CancellationToken cancellationToken)
    {
        FileItem file = await finder.GetFileAsync(ownerId, fileId, cancellationToken);
        FileRename change = new FileRename(file, await locations.OfFolderAsync(ownerId, file.FolderId, cancellationToken), file.Name.Value);
        await names.EnsureAvailableForFileAsync(file, file.FolderId, newName, cancellationToken);
        file.Rename(newName, clock.UtcNow);
        return await PersistAsync(change, cancellationToken);
    }

    private async Task<FileItem> PersistAsync(FileRename change, CancellationToken cancellationToken)
    {
        string newName = change.File.Name.Value;
        await transactions.ExecuteAsync(() => ApplyAsync(change, cancellationToken), () => storage.RenameFileAsync(change.Folder, newName, change.OldName, CancellationToken.None), cancellationToken);
        return change.File;
    }

    private async Task ApplyAsync(FileRename change, CancellationToken cancellationToken)
    {
        await files.UpdateAsync(change.File, cancellationToken);
        await storage.RenameFileAsync(change.Folder, change.OldName, change.File.Name.Value, cancellationToken);
    }
}
