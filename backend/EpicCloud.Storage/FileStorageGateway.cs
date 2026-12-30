using EpicCloud.Domain.Contracts.Gateways;

namespace EpicCloud.Storage;

/// <summary>Plain-file storage gateway; every operation is routed through the exception translator.</summary>
public sealed class FileStorageGateway(
    FolderOperations folders,
    FileOperations files,
    UploadPartStore uploads,
    UserRootRemover userRoots,
    StorageExceptionTranslator translator) : IFileStorageGateway
{
    public Task CreateUserRootAsync(Guid ownerId, CancellationToken cancellationToken) =>
        translator.Run(() => folders.CreateUserRoot(ownerId));

    public Task DeleteUserRootAsync(Guid ownerId, IReadOnlyCollection<Guid> pendingSessionIds, CancellationToken cancellationToken) =>
        translator.Run(() => userRoots.Remove(ownerId, pendingSessionIds));

    public Task CreateFolderAsync(StorageLocation location, CancellationToken cancellationToken) =>
        translator.Run(() => folders.Create(location));

    public Task RenameFolderAsync(StorageLocation location, string newName, CancellationToken cancellationToken) =>
        translator.Run(() => folders.Rename(location, newName));

    public Task MoveFolderAsync(StorageLocation source, StorageLocation targetParent, CancellationToken cancellationToken) =>
        translator.Run(() => folders.Move(source, targetParent));

    public Task DeleteFolderAsync(StorageLocation location, CancellationToken cancellationToken) =>
        translator.Run(() => folders.Delete(location));

    public Task WriteChunkAsync(Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken) =>
        translator.RunAsync(() => uploads.WriteChunkAsync(sessionId, offset, data, cancellationToken));

    public Task<string> ComputeUploadHashAsync(Guid sessionId, CancellationToken cancellationToken) =>
        translator.RunAsync(() => uploads.ComputeHashAsync(sessionId, cancellationToken));

    public Task CommitFileAsync(Guid sessionId, StorageLocation folder, string fileName, CancellationToken cancellationToken) =>
        translator.Run(() => uploads.Commit(sessionId, folder, fileName));

    public Task DiscardUploadAsync(Guid sessionId, CancellationToken cancellationToken) =>
        translator.Run(() => uploads.Discard(sessionId));

    public Task<Stream> OpenReadAsync(StorageLocation folder, string fileName, CancellationToken cancellationToken) =>
        translator.Run(() => files.OpenRead(folder, fileName));

    public Task RenameFileAsync(StorageLocation folder, string fileName, string newName, CancellationToken cancellationToken) =>
        translator.Run(() => files.Rename(folder, fileName, newName));

    public Task MoveFileAsync(StorageLocation folder, string fileName, StorageLocation targetFolder, CancellationToken cancellationToken) =>
        translator.Run(() => files.Move(folder, fileName, targetFolder));

    public Task DeleteFileAsync(StorageLocation folder, string fileName, CancellationToken cancellationToken) =>
        translator.Run(() => files.Delete(folder, fileName));
}
