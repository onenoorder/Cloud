using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Users;

/// <summary>Changes the storage quota of a user; existing files are never removed.</summary>
internal sealed class QuotaSetter(OwnedResourceFinder finder, IUserGateway users, IFileGateway files)
{
    public async Task<UserUsage> SetAsync(Guid userId, long quotaBytes, CancellationToken cancellationToken)
    {
        User user = await finder.GetUserAsync(userId, cancellationToken);
        user.SetQuota(quotaBytes);
        await users.UpdateAsync(user, cancellationToken);
        return new UserUsage(user, await files.SumSizeAsync(userId, cancellationToken));
    }
}
