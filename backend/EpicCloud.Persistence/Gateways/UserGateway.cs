using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.EntityFrameworkCore;
using EpicCloud.Framework.Security;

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

    public Task<User?> FindAdminAsync(CancellationToken cancellationToken) =>
        FindOneAsync(user => user.Role == UserRole.Admin, cancellationToken);

    public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) =>
        ListAsync(Records.OrderBy(user => user.UserNameNormalized), cancellationToken);

    public Task DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await DeleteOwnedDataAsync(userId, cancellationToken);
            await Records.Where(user => user.Id == userId).ExecuteDeleteAsync(cancellationToken);
            Context.ChangeTracker.Clear();
            return true;
        });

    private async Task DeleteOwnedDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        await Context.Set<UploadSessionRecord>().Where(session => session.OwnerId == userId).ExecuteDeleteAsync(cancellationToken);
        await Context.Set<FileRecord>().Where(file => file.OwnerId == userId).ExecuteDeleteAsync(cancellationToken);
        await Context.Set<FolderRecord>().Where(folder => folder.OwnerId == userId).ExecuteDeleteAsync(cancellationToken);
        await Context.Set<RefreshTokenRecord>().Where(token => token.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken) =>
        UpdateRecordAsync(user, record => record.Id == user.Id, cancellationToken);
}
