namespace EpicCloud.Framework.Dtos;

public sealed record FolderContentDto(FolderDto Folder, IReadOnlyList<FolderDto> Folders, IReadOnlyList<FileItemDto> Files);
