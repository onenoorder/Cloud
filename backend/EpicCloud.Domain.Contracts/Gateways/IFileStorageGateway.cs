namespace EpicCloud.Domain.Contracts.Gateways;

public interface IFileStorageGateway
{
    Task CreateUserRootAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Deletes the user's root directory (must be a direct child of the storage root) and the pending part files.</summary>
    Task DeleteUserRootAsync(Guid ownerId, IReadOnlyCollection<Guid> pendingSessionIds, CancellationToken cancellationToken);

    Task CreateFolderAsync(StorageLocation location, CancellationToken cancellationToken);

    Task RenameFolderAsync(StorageLocation location, string newName, CancellationToken cancellationToken);

    Task MoveFolderAsync(StorageLocation source, StorageLocation targetParent, CancellationToken cancellationToken);

    Task DeleteFolderAsync(StorageLocation location, CancellationToken cancellationToken);

    /// <summary>Appends to .uploads/{sessionId}.part; the offset must equal the current part length.</summary>
    Task WriteChunkAsync(Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    /// <summary>SHA3-256 of the part file as lowercase hex.</summary>
    Task<string> ComputeUploadHashAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Atomically moves the part file to the final path.</summary>
    Task CommitFileAsync(Guid sessionId, StorageLocation folder, string fileName, CancellationToken cancellationToken);

    Task DiscardUploadAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(StorageLocation folder, string fileName, CancellationToken cancellationToken);

    Task RenameFileAsync(StorageLocation folder, string fileName, string newName, CancellationToken cancellationToken);

    Task MoveFileAsync(StorageLocation folder, string fileName, StorageLocation targetFolder, CancellationToken cancellationToken);

    Task DeleteFileAsync(StorageLocation folder, string fileName, CancellationToken cancellationToken);
}
