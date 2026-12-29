namespace EpicCloud.Framework.Dtos;

public sealed record FileDownloadDto(string Name, long Size, string ContentType, Stream Content);
