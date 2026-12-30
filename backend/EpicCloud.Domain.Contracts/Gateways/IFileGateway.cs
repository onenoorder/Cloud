using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

public interface IFileGateway
{
    Task<FileItem?> FindAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FileItem>> ListByFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);

    Task<bool> IsNameTakenAsync(Guid ownerId, Guid folderId, ItemName name, Guid? excludeFileId, CancellationToken cancellationToken);

    Task<long> SumSizeAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, long>> SumSizesByOwnerAsync(CancellationToken cancellationToken);

    Task AddAsync(FileItem file, CancellationToken cancellationToken);

    Task UpdateAsync(FileItem file, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken);
}
