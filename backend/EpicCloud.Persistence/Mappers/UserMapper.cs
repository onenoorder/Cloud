using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public sealed class UserMapper : IRecordMapper<UserRecord, User>
{
    public User ToDomain(UserRecord record) =>
        User.Restore(record.Id, UserName.Create(record.UserName), record.PasswordHash, record.RootFolderId, record.QuotaBytes, record.CreatedAt, record.FailedLoginCount, record.LockedUntil);

    public UserRecord ToRecord(User entity)
    {
        UserRecord record = Immutable(entity);
        CopyTo(entity, record);
        return record;
    }

    public void CopyTo(User entity, UserRecord record)
    {
        record.PasswordHash = entity.PasswordHash;
        record.FailedLoginCount = entity.FailedLoginCount;
        record.LockedUntil = entity.LockedUntil;
    }

    private static UserRecord Immutable(User entity) =>
        new() { Id = entity.Id, UserName = entity.UserName.Value, UserNameNormalized = entity.UserName.Normalized, RootFolderId = entity.RootFolderId, QuotaBytes = entity.QuotaBytes, CreatedAt = entity.CreatedAt };
}
