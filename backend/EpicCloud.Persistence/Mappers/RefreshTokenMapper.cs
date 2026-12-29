using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Persistence.Mappers;

public sealed class RefreshTokenMapper : IRecordMapper<RefreshTokenRecord, RefreshToken>
{
    public RefreshToken ToDomain(RefreshTokenRecord record) =>
        RefreshToken.Restore(record.Id, record.UserId, record.TokenHash, record.ExpiresAt, record.RevokedAt);

    public RefreshTokenRecord ToRecord(RefreshToken entity)
    {
        RefreshTokenRecord record = new RefreshTokenRecord { Id = entity.Id, UserId = entity.UserId, TokenHash = entity.TokenHash, ExpiresAt = entity.ExpiresAt };
        CopyTo(entity, record);
        return record;
    }

    public void CopyTo(RefreshToken entity, RefreshTokenRecord record) => record.RevokedAt = entity.RevokedAt;
}
