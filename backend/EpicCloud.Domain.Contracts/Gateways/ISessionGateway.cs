using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

public interface ISessionGateway
{
    Task AddAsync(UploadSession session, CancellationToken cancellationToken);

    Task<UploadSession?> FindAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken);

    Task UpdateAsync(UploadSession session, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, Guid sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListIdsByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);
}
