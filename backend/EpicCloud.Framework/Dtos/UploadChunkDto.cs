namespace EpicCloud.Framework.Dtos;

public sealed record UploadChunkDto(Guid SessionId, long Offset, ReadOnlyMemory<byte> Data);
