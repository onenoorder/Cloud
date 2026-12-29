using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Tests.Support;

internal sealed class UploadSessionBuilder
{
    private Guid ownerId = Guid.NewGuid();
    private Guid folderId = Guid.NewGuid();
    private long expectedSize = 10;
    private long receivedBytes;
    private DateTimeOffset expiresAt = TestClock.Now.AddHours(1);

    public UploadSessionBuilder InFolder(Guid owner, Guid folder)
    {
        ownerId = owner;
        folderId = folder;
        return this;
    }

    public UploadSessionBuilder Received(long received)
    {
        receivedBytes = received;
        return this;
    }

    public UploadSessionBuilder Complete()
    {
        receivedBytes = expectedSize;
        return this;
    }

    public UploadSessionBuilder ExpiredAt(DateTimeOffset value)
    {
        expiresAt = value;
        return this;
    }

    public UploadSession Build() => UploadSession.Restore(
        Guid.NewGuid(), ownerId, folderId, ItemName.Create("upload.bin"), "application/octet-stream", FileSize.Create(expectedSize), receivedBytes, expiresAt);
}
