using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Files;

internal sealed class UploadCompleter(
    StorageApprovalGuard approval,
    OwnedResourceFinder finder,
    UploadExpiryGuard expiryGuard,
    UploadIntegrityVerifier verifier,
    NameUniquenessSpecification names,
    UploadCommitter committer)
{
    public async Task<FileItem> CompleteAsync(Guid ownerId, Guid sessionId, ContentHash expectedHash, CancellationToken cancellationToken)
    {
        UploadSession session = await LoadActiveSessionAsync(ownerId, sessionId, cancellationToken);
        await verifier.EnsureValidAsync(session, expectedHash.Hex, cancellationToken);
        await EnsureTargetStillFreeAsync(session, cancellationToken);
        return await committer.CommitAsync(session, expectedHash, cancellationToken);
    }

    private async Task<UploadSession> LoadActiveSessionAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken)
    {
        await approval.EnsureAsync(ownerId, cancellationToken);
        UploadSession session = await finder.GetSessionAsync(ownerId, sessionId, cancellationToken);
        await expiryGuard.EnsureActiveAsync(session, cancellationToken);
        return session;
    }

    private async Task EnsureTargetStillFreeAsync(UploadSession session, CancellationToken cancellationToken)
    {
        await finder.GetFolderAsync(session.OwnerId, session.TargetFolderId, cancellationToken);
        await names.EnsureAvailableForNewAsync(session.OwnerId, session.TargetFolderId, session.FileName, cancellationToken);
    }
}
