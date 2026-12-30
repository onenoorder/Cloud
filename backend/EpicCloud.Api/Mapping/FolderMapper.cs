using EpicCloud.Api.Errors;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Api.Mapping;

public sealed class FolderMapper(IdParser ids, FileMapper files)
{
    public Folder ToMessage(FolderDto dto) => new()
    {
        Id = dto.Id.ToString(),
        ParentId = dto.ParentId?.ToString() ?? string.Empty,
        Name = dto.Name,
        IsRoot = dto.IsRoot,
    };

    public FolderContent ToMessage(FolderContentDto dto)
    {
        FolderContent content = new FolderContent { Folder = ToMessage(dto.Folder) };
        content.Folders.AddRange(dto.Folders.Select(ToMessage));
        content.Files.AddRange(dto.Files.Select(files.ToMessage));
        return content;
    }

    public Guid ToFolderId(ListFolderRequest request) => ids.Parse(request.FolderId, "folder_id");

    public Guid ToFolderId(DeleteFolderRequest request) => ids.Parse(request.FolderId, "folder_id");

    public CreateFolderDto ToDto(CreateFolderRequest request) =>
        new(ids.Parse(request.ParentId, "parent_id"), request.Name);

    public RenameFolderDto ToDto(RenameFolderRequest request) =>
        new(ids.Parse(request.FolderId, "folder_id"), request.NewName);

    public MoveFolderDto ToDto(MoveFolderRequest request) =>
        new(ids.Parse(request.FolderId, "folder_id"), ids.Parse(request.NewParentId, "new_parent_id"));

    public EnsureFolderPathDto ToDto(EnsureFolderPathRequest request) =>
        new(ids.Parse(request.ParentId, "parent_id"), request.Segments.ToList());
}
