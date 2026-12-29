using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Files;

internal sealed class ChunkAppender(
    OwnedResourceFinder finder,
    UploadExpiryGuard expiryGuard,
    IFileStorageGateway storage,
    ISessionGateway sessions)
{
    public async Task<UploadSession> AppendAsync(Guid ownerId, Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        UploadSession session = await finder.GetSessionAsync(ownerId, sessionId, cancellationToken);
        await expiryGuard.EnsureActiveAsync(session, cancellationToken);
        session.Append(offset, data.Length);
        await storage.WriteChunkAsync(sessionId, offset, data, cancellationToken);
        return await SaveAsync(session, cancellationToken);
    }

    private async Task<UploadSession> SaveAsync(UploadSession session, CancellationToken cancellationToken)
    {
        await sessions.UpdateAsync(session, cancellationToken);
        return session;
    }
}
