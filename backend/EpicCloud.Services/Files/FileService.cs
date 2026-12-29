using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Security;

namespace EpicCloud.Services.Files;

public sealed class FileService(IFileRepository files, DomainOptions options) : IFileService
{
    public async Task<UploadSessionDto> StartUploadAsync(ICallerContext caller, StartUploadDto request, CancellationToken cancellationToken) =>
        UploadSessionMapper.ToDto(await StartSessionAsync(caller.RequireUserId(), request, cancellationToken), options.ChunkSizeBytes);

    public async Task<UploadChunkResultDto> UploadChunkAsync(ICallerContext caller, UploadChunkDto request, CancellationToken cancellationToken) =>
        UploadSessionMapper.ToResultDto(await files.AppendChunkAsync(caller.RequireUserId(), request.SessionId, request.Offset, request.Data, cancellationToken));

    public async Task<FileItemDto> CompleteUploadAsync(ICallerContext caller, CompleteUploadDto request, CancellationToken cancellationToken) =>
        FileItemMapper.ToDto(await files.CompleteUploadAsync(caller.RequireUserId(), request.SessionId, ContentHash.FromHex(request.Sha3_256), cancellationToken));

    public async Task<FileDownloadDto> OpenDownloadAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken) =>
        FileItemMapper.ToDto(await files.OpenDownloadAsync(caller.RequireUserId(), fileId, cancellationToken));

    public async Task<FileItemDto> RenameFileAsync(ICallerContext caller, RenameFileDto request, CancellationToken cancellationToken) =>
        FileItemMapper.ToDto(await files.RenameAsync(caller.RequireUserId(), request.FileId, ItemName.Create(request.NewName), cancellationToken));

    public async Task<FileItemDto> MoveFileAsync(ICallerContext caller, MoveFileDto request, CancellationToken cancellationToken) =>
        FileItemMapper.ToDto(await files.MoveAsync(caller.RequireUserId(), request.FileId, request.NewFolderId, cancellationToken));

    public async Task DeleteFileAsync(ICallerContext caller, Guid fileId, CancellationToken cancellationToken) =>
        await files.DeleteAsync(caller.RequireUserId(), fileId, cancellationToken);

    private Task<UploadSession> StartSessionAsync(Guid ownerId, StartUploadDto request, CancellationToken cancellationToken) =>
        files.StartUploadAsync(ownerId, request.FolderId, ItemName.Create(request.Name), FileSize.Create(request.Size), request.ContentType, cancellationToken);
}
