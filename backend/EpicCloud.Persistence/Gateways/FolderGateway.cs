using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

public sealed class FolderGateway(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<FolderRecord, Folder> mapper)
    : RecordGatewayBase<FolderRecord, Folder>(context, guard, mapper), IFolderGateway
{
    public Task<Folder?> FindAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        FindOneAsync(folder => folder.OwnerId == ownerId && folder.Id == folderId, cancellationToken);

    public Task<IReadOnlyList<Folder>> ListChildrenAsync(Guid ownerId, Guid parentId, CancellationToken cancellationToken) =>
        ListAsync(Records.Where(folder => folder.OwnerId == ownerId && folder.ParentId == parentId).OrderBy(folder => folder.NameNormalized), cancellationToken);

    public Task<IReadOnlyList<Folder>> GetPathAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        RunAsync(async () => ToTopDown(await CollectAncestorsAsync(ownerId, folderId, cancellationToken)));

    public Task<bool> IsNameTakenAsync(Guid ownerId, Guid parentId, ItemName name, Guid? excludeFolderId, CancellationToken cancellationToken)
    {
        string normalized = name.Normalized;
        return AnyAsync(folder => folder.OwnerId == ownerId && folder.ParentId == parentId && folder.NameNormalized == normalized && (excludeFolderId == null || folder.Id != excludeFolderId), cancellationToken);
    }

    public Task AddAsync(Folder folder, CancellationToken cancellationToken) => AddRecordAsync(folder, cancellationToken);

    public Task<Folder?> FindChildAsync(Guid ownerId, Guid parentId, ItemName name, CancellationToken cancellationToken)
    {
        string normalized = name.Normalized;
        return FindOneAsync(folder => folder.OwnerId == ownerId && folder.ParentId == parentId && folder.NameNormalized == normalized, cancellationToken);
    }

    public Task UpdateAsync(Folder folder, CancellationToken cancellationToken) =>
        UpdateRecordAsync(folder, record => record.OwnerId == folder.OwnerId && record.Id == folder.Id, cancellationToken);

    public Task DeleteAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        DeleteWhereAsync(folder => folder.OwnerId == ownerId && folder.Id == folderId, cancellationToken);

    private IReadOnlyList<Folder> ToTopDown(List<FolderRecord> bottomUp) =>
        Enumerable.Reverse(bottomUp).Select(Mapper.ToDomain).ToList();

    private async Task<List<FolderRecord>> CollectAncestorsAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken)
    {
        List<FolderRecord> chain = new List<FolderRecord>();
        await ClimbAsync(chain, await FindRecordAsync(ownerId, folderId, cancellationToken), cancellationToken);
        return chain;
    }

    private async Task ClimbAsync(List<FolderRecord> chain, FolderRecord? current, CancellationToken cancellationToken)
    {
        while (IsPathMember(current, chain))
        {
            chain.Add(current!);
            current = await FindRecordAsync(current!.OwnerId, current.ParentId!.Value, cancellationToken);
        }
    }
    private static bool IsPathMember(FolderRecord? current, List<FolderRecord> chain) =>
        current is { ParentId: not null } && chain.All(visited => visited.Id != current.Id);

    private Task<FolderRecord?> FindRecordAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        Records.AsNoTracking().FirstOrDefaultAsync(folder => folder.OwnerId == ownerId && folder.Id == folderId, cancellationToken);
}
