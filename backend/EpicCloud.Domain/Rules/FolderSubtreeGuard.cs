using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

/// <summary>A folder cannot be moved into itself or one of its own subfolders.</summary>
internal sealed class FolderSubtreeGuard(OwnedResourceFinder finder, IFolderGateway folders)
{
    public async Task EnsureMoveAllowedAsync(Folder folder, Guid newParentId, CancellationToken cancellationToken)
    {
        await finder.GetFolderAsync(folder.OwnerId, newParentId, cancellationToken);
        IReadOnlyList<Folder> path = await folders.GetPathAsync(folder.OwnerId, newParentId, cancellationToken);
        EnsureNotInside(path, folder.Id);
    }

    private static void EnsureNotInside(IReadOnlyList<Folder> targetPath, Guid folderId)
    {
        if (targetPath.Any(ancestor => ancestor.Id == folderId))
        {
            throw new ValidationException("A folder cannot be moved into itself or its own subfolder.");
        }
    }
}
