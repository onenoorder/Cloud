using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Gateways;

public sealed class UserGateway(EpicCloudDbContext context, IDatabaseGuard guard, IRecordMapper<UserRecord, User> mapper)
    : RecordGatewayBase<UserRecord, User>(context, guard, mapper), IUserGateway
{
    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        FindOneAsync(user => user.Id == userId, cancellationToken);

    public Task<User?> FindByUserNameAsync(UserName userName, CancellationToken cancellationToken)
    {
        string normalized = userName.Normalized;
        return FindOneAsync(user => user.UserNameNormalized == normalized, cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken) => AddRecordAsync(user, cancellationToken);

    public Task UpdateAsync(User user, CancellationToken cancellationToken) =>
        UpdateRecordAsync(user, record => record.Id == user.Id, cancellationToken);
}
