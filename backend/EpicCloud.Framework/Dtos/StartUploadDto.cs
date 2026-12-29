namespace EpicCloud.Framework.Dtos;

public sealed record StartUploadDto(Guid FolderId, string Name, long Size, string ContentType);
