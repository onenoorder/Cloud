using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

/// <summary>A folder and a file cannot share a name (case-insensitive) inside the same folder.</summary>
internal sealed class NameUniquenessSpecification(IFolderGateway folders, IFileGateway files)
{
    public Task EnsureAvailableForNewAsync(Guid ownerId, Guid folderId, ItemName name, CancellationToken cancellationToken) =>
        EnsureAvailableAsync(ownerId, folderId, name, null, null, cancellationToken);

    public Task EnsureAvailableForFolderAsync(Folder folder, Guid parentId, ItemName name, CancellationToken cancellationToken) =>
        EnsureAvailableAsync(folder.OwnerId, parentId, name, folder.Id, null, cancellationToken);

    public Task EnsureAvailableForFileAsync(FileItem file, Guid folderId, ItemName name, CancellationToken cancellationToken) =>
        EnsureAvailableAsync(file.OwnerId, folderId, name, null, file.Id, cancellationToken);

    private async Task EnsureAvailableAsync(Guid ownerId, Guid folderId, ItemName name, Guid? excludeFolderId, Guid? excludeFileId, CancellationToken cancellationToken)
    {
        bool taken = await folders.IsNameTakenAsync(ownerId, folderId, name, excludeFolderId, cancellationToken)
            || await files.IsNameTakenAsync(ownerId, folderId, name, excludeFileId, cancellationToken);
        EnsureNotTaken(taken);
    }

    private static void EnsureNotTaken(bool taken)
    {
        if (taken)
        {
            throw new ConflictException("An item with this name already exists in the folder.");
        }
    }
}
