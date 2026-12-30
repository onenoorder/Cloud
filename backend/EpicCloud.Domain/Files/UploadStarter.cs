using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

internal sealed class UploadStarter(
    StorageApprovalGuard approval,
    OwnedResourceFinder finder,
    NameUniquenessSpecification names,
    QuotaGuard quota,
    ISessionGateway sessions,
    IClock clock,
    DomainOptions options)
{
    public async Task<UploadSession> StartAsync(Guid ownerId, Guid folderId, ItemName name, FileSize size, string contentType, CancellationToken cancellationToken)
    {
        await approval.EnsureAsync(ownerId, cancellationToken);
        await finder.GetFolderAsync(ownerId, folderId, cancellationToken);
        await names.EnsureAvailableForNewAsync(ownerId, folderId, name, cancellationToken);
        await quota.EnsureWithinQuotaAsync(ownerId, size, cancellationToken);
        return await CreateAsync(UploadSession.Start(ownerId, folderId, name, contentType, size, clock.UtcNow + options.UploadSessionLifetime), cancellationToken);
    }

    private async Task<UploadSession> CreateAsync(UploadSession session, CancellationToken cancellationToken)
    {
        await sessions.AddAsync(session, cancellationToken);
        return session;
    }
}
