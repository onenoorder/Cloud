using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

/// <summary>Removes an upload session and its part file together.</summary>
internal sealed class UploadDiscarder(ISessionGateway sessions, IFileStorageGateway storage, DomainTransactionRunner transactions)
{
    public Task DiscardAsync(UploadSession session, CancellationToken cancellationToken) =>
        transactions.ExecuteAsync(() => RemoveAsync(session, cancellationToken), cancellationToken);

    public async Task RejectAsync(UploadSession session, string message, CancellationToken cancellationToken)
    {
        await DiscardAsync(session, cancellationToken);
        throw new ValidationException(message);
    }

    private async Task RemoveAsync(UploadSession session, CancellationToken cancellationToken)
    {
        await sessions.DeleteAsync(session.OwnerId, session.Id, cancellationToken);
        await storage.DiscardUploadAsync(session.Id, cancellationToken);
    }
}
