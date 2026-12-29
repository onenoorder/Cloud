using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

internal sealed class QuotaGuard(OwnedResourceFinder finder, IFileGateway files)
{
    public async Task EnsureWithinQuotaAsync(Guid ownerId, FileSize size, CancellationToken cancellationToken)
    {
        User user = await finder.GetUserAsync(ownerId, cancellationToken);
        long used = await files.SumSizeAsync(ownerId, cancellationToken);
        EnsureFits(user.QuotaBytes, used, size.Bytes);
    }

    private static void EnsureFits(long quota, long used, long requested)
    {
        if (used + requested > quota)
        {
            throw new QuotaExceededException("The storage quota would be exceeded.");
        }
    }
}
