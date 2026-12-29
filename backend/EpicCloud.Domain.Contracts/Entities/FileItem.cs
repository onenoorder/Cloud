using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed class FileItem
{
    private FileItem(Guid id, Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, ContentHash hash, DateTimeOffset modifiedAt)
    {
        Id = id;
        OwnerId = ownerId;
        FolderId = folderId;
        Name = name;
        Size = size;
        ContentType = contentType;
        Hash = hash;
        ModifiedAt = modifiedAt;
    }

    public Guid Id { get; }

    public Guid OwnerId { get; }

    public Guid FolderId { get; private set; }

    public ItemName Name { get; private set; }

    public FileSize Size { get; }

    public string ContentType { get; }

    public ContentHash Hash { get; }

    public DateTimeOffset ModifiedAt { get; private set; }

    public static FileItem Create(Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, ContentHash hash, DateTimeOffset now) =>
        new(Guid.NewGuid(), ownerId, folderId, name, size, contentType, hash, now);

    public static FileItem Restore(Guid id, Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, ContentHash hash, DateTimeOffset modifiedAt) =>
        new(id, ownerId, folderId, name, size, contentType, hash, modifiedAt);

    public void Rename(ItemName newName, DateTimeOffset now)
    {
        Name = newName;
        ModifiedAt = now;
    }

    public void MoveTo(Guid newFolderId, DateTimeOffset now)
    {
        FolderId = newFolderId;
        ModifiedAt = now;
    }
}
