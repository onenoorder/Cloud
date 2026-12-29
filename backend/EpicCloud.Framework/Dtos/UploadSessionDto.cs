namespace EpicCloud.Framework.Dtos;

public sealed record UploadSessionDto(Guid SessionId, int ChunkSize, DateTimeOffset ExpiresAt);
