using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

public sealed class RefreshTokenGateway(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<RefreshTokenRecord, RefreshToken> mapper)
    : RecordGatewayBase<RefreshTokenRecord, RefreshToken>(context, guard, mapper), IRefreshTokenGateway
{
    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken) => AddRecordAsync(token, cancellationToken);

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        FindOneAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public Task UpdateAsync(RefreshToken token, CancellationToken cancellationToken) =>
        UpdateRecordAsync(token, record => record.Id == token.Id, cancellationToken);

    public Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await Records.Where(token => token.UserId == userId && token.RevokedAt == null).ExecuteUpdateAsync(set => set.SetProperty(token => token.RevokedAt, (DateTimeOffset?)now), cancellationToken);
            Context.ChangeTracker.Clear();
            return true;
        });
}
