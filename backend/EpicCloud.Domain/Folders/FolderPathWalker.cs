using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

/// <summary>Reuses an existing child folder (case-insensitive) or creates it, segment by segment.</summary>
internal sealed class FolderPathWalker(NameUniquenessSpecification names, IFolderGateway folders, IFileStorageGateway storage)
{
    public async Task<Folder> WalkAsync(PathWalk walk, PathCursor start, CancellationToken cancellationToken)
    {
        PathCursor cursor = start;
        foreach (ItemName segment in walk.Path.Segments)
        {
            cursor = await StepAsync(walk, cursor, segment, cancellationToken);
        }

        return cursor.Folder;
    }

    private async Task<PathCursor> StepAsync(PathWalk walk, PathCursor cursor, ItemName segment, CancellationToken cancellationToken)
    {
        Folder child = await folders.FindChildAsync(walk.OwnerId, cursor.Folder.Id, segment, cancellationToken)
            ?? await CreateAsync(walk, cursor, segment, cancellationToken);
        return new PathCursor(child, StorageLocations.Child(cursor.Location, child.Name.Value));
    }

    private async Task<Folder> CreateAsync(PathWalk walk, PathCursor cursor, ItemName segment, CancellationToken cancellationToken)
    {
        await names.EnsureAvailableForNewAsync(walk.OwnerId, cursor.Folder.Id, segment, cancellationToken);
        Folder folder = Folder.CreateChild(walk.OwnerId, cursor.Folder.Id, segment);
        await PersistAsync(walk, folder, StorageLocations.Child(cursor.Location, segment.Value), cancellationToken);
        return folder;
    }

    private async Task PersistAsync(PathWalk walk, Folder folder, StorageLocation location, CancellationToken cancellationToken)
    {
        await folders.AddAsync(folder, cancellationToken);
        await storage.CreateFolderAsync(location, cancellationToken);
        walk.Created.Add(location);
    }
}
