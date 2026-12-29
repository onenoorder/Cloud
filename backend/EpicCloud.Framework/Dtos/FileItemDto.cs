namespace EpicCloud.Framework.Dtos;

public sealed record FileItemDto(Guid Id, Guid FolderId, string Name, long Size, string ContentType, string Sha3_256, DateTimeOffset ModifiedAt);
