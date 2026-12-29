using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Services;
using Grpc.Core;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Api.Services;

public sealed class FileGrpcService(
    IFileService files,
    FileMapper mapper,
    FileChunkStreamer streamer,
    ICallerContextAccessor callers) : FileService.FileServiceBase
{
    public override async Task<UploadSession> StartUpload(StartUploadRequest request, ServerCallContext context)
    {
        UploadSessionDto dto = await files.StartUploadAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<UploadChunkResponse> UploadChunk(UploadChunkRequest request, ServerCallContext context)
    {
        UploadChunkResultDto dto = await files.UploadChunkAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<FileItem> CompleteUpload(CompleteUploadRequest request, ServerCallContext context)
    {
        FileItemDto dto = await files.CompleteUploadAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task Download(DownloadRequest request, IServerStreamWriter<FileChunk> responseStream, ServerCallContext context)
    {
        FileDownloadDto download = await files.OpenDownloadAsync(callers.Get(context), mapper.ToFileId(request), context.CancellationToken);
        await streamer.StreamAsync(download, responseStream, context.CancellationToken);
    }

    public override async Task<FileItem> RenameFile(RenameFileRequest request, ServerCallContext context)
    {
        FileItemDto dto = await files.RenameFileAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<FileItem> MoveFile(MoveFileRequest request, ServerCallContext context)
    {
        FileItemDto dto = await files.MoveFileAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Empty> DeleteFile(DeleteFileRequest request, ServerCallContext context)
    {
        await files.DeleteFileAsync(callers.Get(context), mapper.ToFileId(request), context.CancellationToken);
        return new Empty();
    }
}
