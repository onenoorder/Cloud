using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public sealed class FileMapper : IRecordMapper<FileRecord, FileItem>
{
    public FileItem ToDomain(FileRecord record) =>
        FileItem.Restore(record.Id, record.OwnerId, record.FolderId, ItemName.Create(record.Name), FileSize.Create(record.SizeBytes), record.ContentType, ContentHash.FromHex(record.ContentHash), record.ModifiedAt);

    public FileRecord ToRecord(FileItem entity)
    {
        FileRecord record = Immutable(entity);
        CopyTo(entity, record);
        return record;
    }

    public void CopyTo(FileItem entity, FileRecord record)
    {
        record.FolderId = entity.FolderId;
        record.Name = entity.Name.Value;
        record.NameNormalized = entity.Name.Normalized;
        record.ModifiedAt = entity.ModifiedAt;
    }

    private static FileRecord Immutable(FileItem entity) =>
        new() { Id = entity.Id, OwnerId = entity.OwnerId, SizeBytes = entity.Size.Bytes, ContentType = entity.ContentType, ContentHash = entity.Hash.Hex };
}
