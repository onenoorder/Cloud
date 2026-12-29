using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed class Folder
{
    private Folder(Guid id, Guid ownerId, Guid? parentId, ItemName name)
    {
        Id = id;
        OwnerId = ownerId;
        ParentId = parentId;
        Name = name;
    }

    public Guid Id { get; }

    public Guid OwnerId { get; }

    public Guid? ParentId { get; private set; }

    public ItemName Name { get; private set; }

    public bool IsRoot => ParentId is null;

    public static Folder CreateRoot(Guid ownerId) => new(Guid.NewGuid(), ownerId, null, ItemName.Create("root"));

    public static Folder CreateChild(Guid ownerId, Guid parentId, ItemName name) => new(Guid.NewGuid(), ownerId, parentId, name);

    public static Folder Restore(Guid id, Guid ownerId, Guid? parentId, ItemName name) => new(id, ownerId, parentId, name);

    public void Rename(ItemName newName)
    {
        EnsureNotRoot();
        Name = newName;
    }

    public void MoveTo(Guid newParentId)
    {
        EnsureNotRoot();
        ParentId = newParentId;
    }

    private void EnsureNotRoot()
    {
        if (IsRoot)
        {
            throw new ValidationException("The root folder cannot be renamed, moved or deleted.");
        }
    }

    public void EnsureDeletable() => EnsureNotRoot();
}
