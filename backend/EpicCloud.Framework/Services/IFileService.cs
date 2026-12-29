using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

public interface IFileService
{
    Task<UploadSessionDto> StartUploadAsync(ICallerContext caller, StartUploadDto request, CancellationToken cancellationToken);

    Task<UploadChunkResultDto> UploadChunkAsync(ICallerContext caller, UploadChunkDto request, CancellationToken cancellationToken);

    Task<FileItemDto> CompleteUploadAsync(ICallerContext caller, CompleteUploadDto request, CancellationToken cancellationToken);

    Task<FileDownloadDto> OpenDownloadAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken);

    Task<FileItemDto> RenameFileAsync(ICallerContext caller, RenameFileDto request, CancellationToken cancellationToken);

    Task<FileItemDto> MoveFileAsync(ICallerContext caller, MoveFileDto request, CancellationToken cancellationToken);

    Task DeleteFileAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken);
}
