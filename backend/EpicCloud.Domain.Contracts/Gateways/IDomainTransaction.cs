using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

/// <summary>Disposing without <see cref="CommitAsync"/> rolls the database changes back.</summary>
public interface IDomainTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
