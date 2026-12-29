using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public sealed class UploadSessionMapper : IRecordMapper<UploadSessionRecord, UploadSession>
{
    public UploadSession ToDomain(UploadSessionRecord record) =>
        UploadSession.Restore(record.Id, record.OwnerId, record.TargetFolderId, ItemName.Create(record.FileName), record.ContentType, FileSize.Create(record.ExpectedSize), record.ReceivedBytes, record.ExpiresAt);

    public UploadSessionRecord ToRecord(UploadSession entity)
    {
        UploadSessionRecord record = Immutable(entity);
        CopyTo(entity, record);
        return record;
    }

    public void CopyTo(UploadSession entity, UploadSessionRecord record) => record.ReceivedBytes = entity.ReceivedBytes;

    private static UploadSessionRecord Immutable(UploadSession entity) =>
        new() { Id = entity.Id, OwnerId = entity.OwnerId, TargetFolderId = entity.TargetFolderId, FileName = entity.FileName.Value, ContentType = entity.ContentType, ExpectedSize = entity.ExpectedSize.Bytes, ExpiresAt = entity.ExpiresAt };
}
