using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Services.Files;

public static class FileItemMapper
{
    public static FileItemDto ToDto(FileItem file) =>
        new(file.Id, file.FolderId, file.Name.Value, file.Size.Bytes, file.ContentType, file.Hash.Hex, file.ModifiedAt);

    public static FileDownloadDto ToDto(FileDownload download) =>
        new(download.File.Name.Value, download.File.Size.Bytes, download.File.ContentType, download.Content);
}
