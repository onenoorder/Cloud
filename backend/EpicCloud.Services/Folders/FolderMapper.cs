using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Services.Files;

namespace EpicCloud.Services.Folders;

public static class FolderMapper
{
    public static FolderDto ToDto(Folder folder) =>
        new(folder.Id, folder.ParentId, folder.Name.Value, folder.IsRoot);

    public static FolderContentDto ToDto(FolderContent content) =>
        new(ToDto(content.Folder), content.Folders.Select(ToDto).ToList(), content.Files.Select(FileItemMapper.ToDto).ToList());
}
