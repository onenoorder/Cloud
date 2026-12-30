using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Domain.Rules;

/// <summary>Every write that stores new data needs an approved account (plan.md §10.3).</summary>
internal sealed class StorageApprovalGuard(OwnedResourceFinder finder)
{
    public async Task EnsureAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        User user = await finder.GetUserAsync(ownerId, cancellationToken);
        user.EnsureCanStore();
    }
}
