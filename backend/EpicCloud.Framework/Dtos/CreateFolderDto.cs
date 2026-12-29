namespace EpicCloud.Framework.Dtos;

public sealed record CreateFolderDto(Guid ParentId, string Name);
