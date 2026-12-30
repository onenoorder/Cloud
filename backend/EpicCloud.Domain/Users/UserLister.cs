using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;

namespace EpicCloud.Domain.Users;

/// <summary>Lists the regular users (not the admin) together with the bytes they store.</summary>
internal sealed class UserLister(IUserGateway users, IFileGateway files)
{
    public async Task<IReadOnlyList<UserUsage>> ListAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<User> all = await users.ListAsync(cancellationToken);
        IReadOnlyDictionary<Guid, long> used = await files.SumSizesByOwnerAsync(cancellationToken);
        return all.Where(user => !user.IsAdmin).Select(user => new UserUsage(user, UsedBy(used, user.Id))).ToList();
    }

    private static long UsedBy(IReadOnlyDictionary<Guid, long> used, Guid userId) =>
        used.TryGetValue(userId, out long bytes) ? bytes : 0;
}
