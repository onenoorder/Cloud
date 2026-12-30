using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed class FolderRepository(
    OwnedResourceFinder finder,
    IFolderGateway folders,
    IFileGateway files,
    FolderCreator creator,
    FolderRenamer renamer,
    FolderMover mover,
    FolderDeleter deleter,
    FolderPathEnsurer pathEnsurer) : IFolderRepository
{
    public Task<Folder> GetRootAsync(Guid ownerId, CancellationToken cancellationToken) =>
        finder.GetRootFolderAsync(ownerId, cancellationToken);

    public async Task<FolderContent> ListAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken)
    {
        Folder folder = await finder.GetFolderAsync(ownerId, folderId, cancellationToken);
        IReadOnlyList<Folder> children = await folders.ListChildrenAsync(ownerId, folderId, cancellationToken);
        return new FolderContent(folder, children, await files.ListByFolderAsync(ownerId, folderId, cancellationToken));
    }

    public Task<Folder> CreateAsync(Guid ownerId, Guid parentId, ItemName name, CancellationToken cancellationToken) =>
        creator.CreateAsync(ownerId, parentId, name, cancellationToken);

    public Task<Folder> RenameAsync(Guid ownerId, Guid folderId, ItemName newName, CancellationToken cancellationToken) =>
        renamer.RenameAsync(ownerId, folderId, newName, cancellationToken);

    public Task<Folder> MoveAsync(Guid ownerId, Guid folderId, Guid newParentId, CancellationToken cancellationToken) =>
        mover.MoveAsync(ownerId, folderId, newParentId, cancellationToken);

    public Task DeleteAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        deleter.DeleteAsync(ownerId, folderId, cancellationToken);

    public Task<Folder> EnsurePathAsync(Guid ownerId, Guid parentId, FolderPath path, CancellationToken cancellationToken) =>
        pathEnsurer.EnsureAsync(ownerId, parentId, path, cancellationToken);
}
