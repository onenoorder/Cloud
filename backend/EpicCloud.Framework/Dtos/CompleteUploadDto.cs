namespace EpicCloud.Framework.Dtos;

public sealed record CompleteUploadDto(Guid SessionId, string Sha3_256);
