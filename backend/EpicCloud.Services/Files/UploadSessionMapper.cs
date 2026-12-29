using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Services.Files;

public static class UploadSessionMapper
{
    public static UploadSessionDto ToDto(UploadSession session, int chunkSize) =>
        new(session.Id, chunkSize, session.ExpiresAt);

    public static UploadChunkResultDto ToResultDto(UploadSession session) =>
        new(session.ReceivedBytes);
}
