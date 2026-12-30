namespace EpicCloud.Framework.Dtos;

public sealed record EnsureFolderPathDto(Guid ParentId, IReadOnlyList<string> Segments);
