using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Repositories;

public interface IFileRepository
{
    Task<UploadSession> StartUploadAsync(Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, CancellationToken cancellationToken);

    Task<UploadSession> AppendChunkAsync(Guid ownerId, Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    Task<FileItem> CompleteUploadAsync(Guid ownerId, Guid sessionId, ContentHash expectedHash, CancellationToken cancellationToken);

    Task<FileDownload> OpenDownloadAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken);

    Task<FileItem> RenameAsync(Guid ownerId, Guid fileId, ItemName newName, CancellationToken cancellationToken);

    Task<FileItem> MoveAsync(Guid ownerId, Guid fileId, Guid newFolderId, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken);
}
