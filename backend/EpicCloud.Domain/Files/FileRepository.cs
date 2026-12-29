using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Files;

internal sealed class FileRepository(
    UploadStarter starter,
    ChunkAppender appender,
    UploadCompleter completer,
    FileDownloader downloader,
    FileRenamer renamer,
    FileMover mover,
    FileDeleter deleter) : IFileRepository
{
    public Task<UploadSession> StartUploadAsync(Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, CancellationToken cancellationToken) =>
        starter.StartAsync(ownerId, folderId, name, size, contentType, cancellationToken);

    public Task<UploadSession> AppendChunkAsync(Guid ownerId, Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken) =>
        appender.AppendAsync(ownerId, sessionId, offset, data, cancellationToken);

    public Task<FileItem> CompleteUploadAsync(Guid ownerId, Guid sessionId, ContentHash expectedHash, CancellationToken cancellationToken) =>
        completer.CompleteAsync(ownerId, sessionId, expectedHash, cancellationToken);

    public Task<FileDownload> OpenDownloadAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken) =>
        downloader.OpenAsync(ownerId, fileId, cancellationToken);

    public Task<FileItem> RenameAsync(Guid ownerId, Guid fileId, ItemName newName, CancellationToken cancellationToken) =>
        renamer.RenameAsync(ownerId, fileId, newName, cancellationToken);

    public Task<FileItem> MoveAsync(Guid ownerId, Guid fileId, Guid newFolderId, CancellationToken cancellationToken) =>
        mover.MoveAsync(ownerId, fileId, newFolderId, cancellationToken);

    public Task DeleteAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken) =>
        deleter.DeleteAsync(ownerId, fileId, cancellationToken);
}
