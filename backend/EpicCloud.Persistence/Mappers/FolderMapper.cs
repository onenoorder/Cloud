using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public sealed class FolderMapper : IRecordMapper<FolderRecord, Folder>
{
    public Folder ToDomain(FolderRecord record) =>
        Folder.Restore(record.Id, record.OwnerId, record.ParentId, ItemName.Create(record.Name));

    public FolderRecord ToRecord(Folder entity)
    {
        FolderRecord record = new FolderRecord { Id = entity.Id, OwnerId = entity.OwnerId };
        CopyTo(entity, record);
        return record;
    }

    public void CopyTo(Folder entity, FolderRecord record)
    {
        record.ParentId = entity.ParentId;
        record.Name = entity.Name.Value;
        record.NameNormalized = entity.Name.Normalized;
    }
}
