using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Logging;

public sealed class LoggingFolderService(IFolderService inner, IUseCaseLogger logger) : IFolderService
{
    public Task<FolderDto> GetRootAsync(ICallerContext caller, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "GetRoot"), () => inner.GetRootAsync(caller, cancellationToken));

    public Task<FolderContentDto> ListFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "ListFolder", folderId), () => inner.ListFolderAsync(caller, folderId, cancellationToken));

    public Task<FolderDto> CreateFolderAsync(ICallerContext caller, CreateFolderDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "CreateFolder", request.ParentId), () => inner.CreateFolderAsync(caller, request, cancellationToken));

    public Task<FolderDto> RenameFolderAsync(ICallerContext caller, RenameFolderDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "RenameFolder", request.FolderId), () => inner.RenameFolderAsync(caller, request, cancellationToken));

    public Task<FolderDto> MoveFolderAsync(ICallerContext caller, MoveFolderDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "MoveFolder", request.FolderId), () => inner.MoveFolderAsync(caller, request, cancellationToken));

    public Task DeleteFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "DeleteFolder", folderId), () => inner.DeleteFolderAsync(caller, folderId, cancellationToken));

    public Task<FolderDto> EnsureFolderPathAsync(ICallerContext caller, EnsureFolderPathDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "EnsureFolderPath", request.ParentId), () => inner.EnsureFolderPathAsync(caller, request, cancellationToken));
}
