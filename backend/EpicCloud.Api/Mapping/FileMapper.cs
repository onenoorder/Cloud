using EpicCloud.Api.Errors;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;

namespace EpicCloud.Api.Mapping;

public sealed class FileMapper(IdParser ids)
{
    public FileItem ToMessage(FileItemDto dto) => new()
    {
        Id = dto.Id.ToString(),
        FolderId = dto.FolderId.ToString(),
        Name = dto.Name,
        Size = dto.Size,
        ContentType = dto.ContentType,
        Sha3256 = dto.Sha3_256,
        ModifiedAt = Timestamp.FromDateTimeOffset(dto.ModifiedAt),
    };

    public StartUploadDto ToDto(StartUploadRequest request) =>
        new(ids.Parse(request.FolderId, "folder_id"), request.Name, request.Size, request.ContentType);

    public UploadChunkDto ToDto(UploadChunkRequest request) =>
        new(ids.Parse(request.SessionId, "session_id"), request.Offset, request.Data.Memory);

    public CompleteUploadDto ToDto(CompleteUploadRequest request) =>
        new(ids.Parse(request.SessionId, "session_id"), request.Sha3256);

    public RenameFileDto ToDto(RenameFileRequest request) =>
        new(ids.Parse(request.FileId, "file_id"), request.NewName);

    public MoveFileDto ToDto(MoveFileRequest request) =>
        new(ids.Parse(request.FileId, "file_id"), ids.Parse(request.NewFolderId, "new_folder_id"));

    public Guid ToFileId(DownloadRequest request) => ids.Parse(request.FileId, "file_id");

    public Guid ToFileId(DeleteFileRequest request) => ids.Parse(request.FileId, "file_id");

    public UploadSession ToMessage(UploadSessionDto dto) => new()
    {
        SessionId = dto.SessionId.ToString(),
        ChunkSize = dto.ChunkSize,
        ExpiresAt = Timestamp.FromDateTimeOffset(dto.ExpiresAt),
    };

    public UploadChunkResponse ToMessage(UploadChunkResultDto dto) => new() { ReceivedBytes = dto.ReceivedBytes };

    /// <summary>Only name, size and content type are known when a download is opened.</summary>
    public FileChunk ToHeaderChunk(FileDownloadDto dto) => new()
    {
        File = new FileItem { Name = dto.Name, Size = dto.Size, ContentType = dto.ContentType },
    };

    public FileChunk ToDataChunk(byte[] buffer, int count) => new() { Data = ByteString.CopyFrom(buffer, 0, count) };
}
