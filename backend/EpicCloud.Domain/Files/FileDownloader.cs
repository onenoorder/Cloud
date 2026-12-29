using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Files;

internal sealed class FileDownloader(OwnedResourceFinder finder, StorageLocationResolver locations, IFileStorageGateway storage)
{
    public async Task<FileDownload> OpenAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken)
    {
        FileItem file = await finder.GetFileAsync(ownerId, fileId, cancellationToken);
        StorageLocation folder = await locations.OfFolderAsync(ownerId, file.FolderId, cancellationToken);
        Stream content = await storage.OpenReadAsync(folder, file.Name.Value, cancellationToken);
        return new FileDownload(file, content);
    }
}
