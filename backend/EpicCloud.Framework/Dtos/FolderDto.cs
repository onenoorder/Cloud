namespace EpicCloud.Framework.Dtos;

public sealed record FolderDto(Guid Id, Guid? ParentId, string Name, bool IsRoot);
