using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;

namespace EpicCloud.Domain.Rules;

/// <summary>Maps a folder id to the disk location (user id + folder names) used by the storage gateway.</summary>
internal sealed class StorageLocationResolver(IFolderGateway folders)
{
    public async Task<StorageLocation> OfFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Folder> path = await folders.GetPathAsync(ownerId, folderId, cancellationToken);
        return new StorageLocation(ownerId, path.Select(folder => folder.Name.Value).ToList());
    }
}
