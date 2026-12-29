using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Logging;

public sealed class LoggingFileService(IFileService inner, IUseCaseLogger logger) : IFileService
{
    public Task<UploadSessionDto> StartUploadAsync(ICallerContext caller, StartUploadDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "StartUpload", request.FolderId), () => inner.StartUploadAsync(caller, request, cancellationToken));

    public Task<UploadChunkResultDto> UploadChunkAsync(ICallerContext caller, UploadChunkDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "UploadChunk", request.SessionId), () => inner.UploadChunkAsync(caller, request, cancellationToken));

    public Task<FileItemDto> CompleteUploadAsync(ICallerContext caller, CompleteUploadDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "CompleteUpload", request.SessionId), () => inner.CompleteUploadAsync(caller, request, cancellationToken));

    public Task<FileDownloadDto> OpenDownloadAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "OpenDownload", fileId), () => inner.OpenDownloadAsync(caller, fileId, cancellationToken));

    public Task<FileItemDto> RenameFileAsync(ICallerContext caller, RenameFileDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "RenameFile", request.FileId), () => inner.RenameFileAsync(caller, request, cancellationToken));

    public Task<FileItemDto> MoveFileAsync(ICallerContext caller, MoveFileDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "MoveFile", request.FileId), () => inner.MoveFileAsync(caller, request, cancellationToken));

    public Task DeleteFileAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "DeleteFile", fileId), () => inner.DeleteFileAsync(caller, fileId, cancellationToken));
}
