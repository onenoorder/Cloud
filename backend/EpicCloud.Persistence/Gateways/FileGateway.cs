using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

public sealed class FileGateway(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<FileRecord, FileItem> mapper)
    : RecordGatewayBase<FileRecord, FileItem>(context, guard, mapper), IFileGateway
{
    public Task<FileItem?> FindAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken) =>
        FindOneAsync(file => file.OwnerId == ownerId && file.Id == fileId, cancellationToken);

    public Task<IReadOnlyList<FileItem>> ListByFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        ListAsync(Records.Where(file => file.OwnerId == ownerId && file.FolderId == folderId).OrderBy(file => file.NameNormalized), cancellationToken);

    public Task<bool> IsNameTakenAsync(Guid ownerId, Guid folderId, ItemName name, Guid? excludeFileId, CancellationToken cancellationToken)
    {
        string normalized = name.Normalized;
        return AnyAsync(file => file.OwnerId == ownerId && file.FolderId == folderId && file.NameNormalized == normalized && (excludeFileId == null || file.Id != excludeFileId), cancellationToken);
    }

    public Task<long> SumSizeAsync(Guid ownerId, CancellationToken cancellationToken) =>
        RunAsync(() => Records.Where(file => file.OwnerId == ownerId).SumAsync(file => file.SizeBytes, cancellationToken));

    public Task<IReadOnlyDictionary<Guid, long>> SumSizesByOwnerAsync(CancellationToken cancellationToken) =>
        RunAsync(async () => (IReadOnlyDictionary<Guid, long>)await Records.GroupBy(file => file.OwnerId).Select(group => new { group.Key, Total = group.Sum(file => file.SizeBytes) }).ToDictionaryAsync(row => row.Key, row => row.Total, cancellationToken));

    public Task AddAsync(FileItem file, CancellationToken cancellationToken) => AddRecordAsync(file, cancellationToken);

    public Task UpdateAsync(FileItem file, CancellationToken cancellationToken) =>
        UpdateRecordAsync(file, record => record.OwnerId == file.OwnerId && record.Id == file.Id, cancellationToken);

    public Task DeleteAsync(Guid ownerId, Guid fileId, CancellationToken cancellationToken) =>
        DeleteWhereAsync(file => file.OwnerId == ownerId && file.Id == fileId, cancellationToken);
}
