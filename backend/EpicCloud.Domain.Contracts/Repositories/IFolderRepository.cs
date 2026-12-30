using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Repositories;

/// <summary>Folders of other owners are reported as NotFoundException.</summary>
public interface IFolderRepository
{
    Task<Folder> GetRootAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<FolderContent> ListAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);

    Task<Folder> CreateAsync(Guid ownerId, Guid parentId, ItemName name, CancellationToken cancellationToken);

    Task<Folder> RenameAsync(Guid ownerId, Guid folderId, ItemName newName, CancellationToken cancellationToken);

    Task<Folder> MoveAsync(Guid ownerId, Guid folderId, Guid newParentId, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);

    /// <summary>Get-or-create of every segment below the parent; returns the deepest folder.</summary>
    Task<Folder> EnsurePathAsync(Guid ownerId, Guid parentId, FolderPath path, CancellationToken cancellationToken);
}
