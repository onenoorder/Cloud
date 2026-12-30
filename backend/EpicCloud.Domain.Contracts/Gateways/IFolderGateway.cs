using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

public interface IFolderGateway
{
    Task<Folder?> FindAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Folder>> ListChildrenAsync(Guid ownerId, Guid parentId, CancellationToken cancellationToken);

    /// <summary>Ancestors of the folder from the top down, including the folder itself but excluding the root.</summary>
    Task<IReadOnlyList<Folder>> GetPathAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);

    Task<bool> IsNameTakenAsync(Guid ownerId, Guid parentId, ItemName name, Guid? excludeFolderId, CancellationToken cancellationToken);

    /// <summary>Case-insensitive lookup of a direct child folder.</summary>
    Task<Folder?> FindChildAsync(Guid ownerId, Guid parentId, ItemName name, CancellationToken cancellationToken);

    Task AddAsync(Folder folder, CancellationToken cancellationToken);

    Task UpdateAsync(Folder folder, CancellationToken cancellationToken);

    /// <summary>Deletes the folder with all subfolders and files.</summary>
    Task DeleteAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);
}
