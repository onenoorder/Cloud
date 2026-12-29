using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed class UploadSession
{
    private UploadSession(Guid id, Guid ownerId, Guid targetFolderId, ItemName fileName, string contentType, FileSize expectedSize, long receivedBytes, DateTimeOffset expiresAt)
    {
        Id = id;
        OwnerId = ownerId;
        TargetFolderId = targetFolderId;
        FileName = fileName;
        ContentType = contentType;
        ExpectedSize = expectedSize;
        ReceivedBytes = receivedBytes;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; }

    public Guid OwnerId { get; }

    public Guid TargetFolderId { get; }

    public ItemName FileName { get; }

    public string ContentType { get; }

    public FileSize ExpectedSize { get; }

    public long ReceivedBytes { get; private set; }

    public DateTimeOffset ExpiresAt { get; }

    public bool IsComplete => ReceivedBytes == ExpectedSize.Bytes;

    public static UploadSession Start(Guid ownerId, Guid targetFolderId, ItemName fileName, string contentType, FileSize expectedSize, DateTimeOffset expiresAt) =>
        new(Guid.NewGuid(), ownerId, targetFolderId, fileName, contentType, expectedSize, 0, expiresAt);

    public static UploadSession Restore(Guid id, Guid ownerId, Guid targetFolderId, ItemName fileName, string contentType, FileSize expectedSize, long receivedBytes, DateTimeOffset expiresAt) =>
        new(id, ownerId, targetFolderId, fileName, contentType, expectedSize, receivedBytes, expiresAt);

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    /// <summary>Chunks must arrive in order and never exceed the announced size.</summary>
    public void Append(long offset, int length)
    {
        EnsureExpectedOffset(offset);
        EnsureWithinExpectedSize(length);
        ReceivedBytes += length;
    }

    private void EnsureExpectedOffset(long offset)
    {
        if (offset != ReceivedBytes)
        {
            throw new ConflictException("Chunk offset does not match the bytes received so far.");
        }
    }

    private void EnsureWithinExpectedSize(int length)
    {
        if (length < 0 || ReceivedBytes + length > ExpectedSize.Bytes)
        {
            throw new ValidationException("Chunk exceeds the announced file size.");
        }
    }
}
