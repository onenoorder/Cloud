using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

/// <summary>Loads resources by owner; a missing or foreign resource is reported with the same generic NotFound.</summary>
internal sealed class OwnedResourceFinder(IUserGateway users, IFolderGateway folders, IFileGateway files, ISessionGateway sessions)
{
    public async Task<User> GetUserAsync(Guid userId, CancellationToken cancellationToken) =>
        Require(await users.FindByIdAsync(userId, cancellationToken), "User not found.");

    public async Task<Folder> GetFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        Require(await folders.FindAsync(ownerId, folderId, cancellationToken), "Folder not found.");

    public async Task<Folder> GetRootFolderAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await GetFolderAsync(ownerId, (await GetUserAsync(ownerId, cancellationToken)).RequireRootFolderId(), cancellationToken);

    public async Task<FileItem> GetFileAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken) =>
        Require(await files.FindAsync(ownerId, fileId, cancellationToken), "File not found.");

    public async Task<UploadSession> GetSessionAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken) =>
        Require(await sessions.FindAsync(ownerId, sessionId, cancellationToken), "Upload session not found.");

    private static T Require<T>(T? resource, string message)
        where T : class => resource ?? throw new NotFoundException(message);
}
