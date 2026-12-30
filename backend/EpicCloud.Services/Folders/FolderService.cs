using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Security;

namespace EpicCloud.Services.Folders;

public sealed class FolderService(IFolderRepository folders, DomainOptions options) : IFolderService
{
    public async Task<FolderDto> GetRootAsync(ICallerContext caller, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.GetRootAsync(caller.RequireUserId(), cancellationToken));

    public async Task<FolderContentDto> ListFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.ListAsync(caller.RequireUserId(), folderId, cancellationToken));

    public async Task<FolderDto> CreateFolderAsync(ICallerContext caller, CreateFolderDto request, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.CreateAsync(caller.RequireUserId(), request.ParentId, ItemName.Create(request.Name), cancellationToken));

    public async Task<FolderDto> RenameFolderAsync(ICallerContext caller, RenameFolderDto request, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.RenameAsync(caller.RequireUserId(), request.FolderId, ItemName.Create(request.NewName), cancellationToken));

    public async Task<FolderDto> MoveFolderAsync(ICallerContext caller, MoveFolderDto request, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.MoveAsync(caller.RequireUserId(), request.FolderId, request.NewParentId, cancellationToken));

    public async Task DeleteFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken) =>
        await folders.DeleteAsync(caller.RequireUserId(), folderId, cancellationToken);

    public async Task<FolderDto> EnsureFolderPathAsync(ICallerContext caller, EnsureFolderPathDto request, CancellationToken cancellationToken) =>
        FolderMapper.ToDto(await folders.EnsurePathAsync(caller.RequireUserId(), request.ParentId, FolderPath.Create(request.Segments, options.MaxPathSegments), cancellationToken));
}
