using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Files;

internal sealed class ChunkAppender(
    StorageApprovalGuard approval,
    OwnedResourceFinder finder,
    UploadExpiryGuard expiryGuard,
    IFileStorageGateway storage,
    ISessionGateway sessions)
{
    public async Task<UploadSession> AppendAsync(Guid ownerId, Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        UploadSession session = await LoadActiveSessionAsync(ownerId, sessionId, cancellationToken);
        session.Append(offset, data.Length);
        await storage.WriteChunkAsync(sessionId, offset, data, cancellationToken);
        return await SaveAsync(session, cancellationToken);
    }

    private async Task<UploadSession> LoadActiveSessionAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken)
    {
        await approval.EnsureAsync(ownerId, cancellationToken);
        UploadSession session = await finder.GetSessionAsync(ownerId, sessionId, cancellationToken);
        await expiryGuard.EnsureActiveAsync(session, cancellationToken);
        return session;
    }

    private async Task<UploadSession> SaveAsync(UploadSession session, CancellationToken cancellationToken)
    {
        await sessions.UpdateAsync(session, cancellationToken);
        return session;
    }
}
