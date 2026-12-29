using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

/// <summary>Moves the part file to its final place and records the file, in one transaction.</summary>
internal sealed class UploadCommitter(
    StorageLocationResolver locations,
    IFileGateway files,
    ISessionGateway sessions,
    IFileStorageGateway storage,
    IClock clock,
    DomainTransactionRunner transactions)
{
    public async Task<FileItem> CommitAsync(UploadSession session, ContentHash hash, CancellationToken cancellationToken)
    {
        StorageLocation folder = await locations.OfFolderAsync(session.OwnerId, session.TargetFolderId, cancellationToken);
        FileItem file = FileItem.Create(session.OwnerId, session.TargetFolderId, session.FileName, session.ExpectedSize, session.ContentType, hash, clock.UtcNow);
        await transactions.ExecuteAsync(() => ApplyAsync(session, file, folder, cancellationToken), () => storage.DeleteFileAsync(folder, file.Name.Value, CancellationToken.None), cancellationToken);
        return file;
    }

    private async Task ApplyAsync(UploadSession session, FileItem file, StorageLocation folder, CancellationToken cancellationToken)
    {
        await files.AddAsync(file, cancellationToken);
        await sessions.DeleteAsync(session.OwnerId, session.Id, cancellationToken);
        await storage.CommitFileAsync(session.Id, folder, file.Name.Value, cancellationToken);
    }
}
