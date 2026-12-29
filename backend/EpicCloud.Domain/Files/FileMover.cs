using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

internal sealed class FileMover(
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    StorageLocationResolver locations,
    IFileGateway files,
    IFileStorageGateway storage,
    IClock clock,
    DomainTransactionRunner transactions)
{
    public async Task<FileItem> MoveAsync(Guid ownerId, Guid fileId, Guid newFolderId, CancellationToken cancellationToken)
    {
        FileItem file = await finder.GetFileAsync(ownerId, fileId, cancellationToken);
        FileMove move = await PlanAsync(file, newFolderId, cancellationToken);
        await names.EnsureAvailableForFileAsync(file, newFolderId, file.Name, cancellationToken);
        file.MoveTo(newFolderId, clock.UtcNow);
        return await PersistAsync(move, cancellationToken);
    }

    private async Task<FileMove> PlanAsync(FileItem file, Guid newFolderId, CancellationToken cancellationToken)
    {
        await finder.GetFolderAsync(file.OwnerId, newFolderId, cancellationToken);
        StorageLocation source = await locations.OfFolderAsync(file.OwnerId, file.FolderId, cancellationToken);
        StorageLocation target = await locations.OfFolderAsync(file.OwnerId, newFolderId, cancellationToken);
        return new FileMove(file, source, target);
    }

    private async Task<FileItem> PersistAsync(FileMove move, CancellationToken cancellationToken)
    {
        string name = move.File.Name.Value;
        await transactions.ExecuteAsync(() => ApplyAsync(move, cancellationToken), () => storage.MoveFileAsync(move.Target, name, move.Source, CancellationToken.None), cancellationToken);
        return move.File;
    }

    private async Task ApplyAsync(FileMove move, CancellationToken cancellationToken)
    {
        await files.UpdateAsync(move.File, cancellationToken);
        await storage.MoveFileAsync(move.Source, move.File.Name.Value, move.Target, cancellationToken);
    }
}
