using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Gateways;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EpicCloud.Persistence.Gateways;

/// <summary>Disposing without commit rolls back (EF Core semantics).</summary>
public sealed class DomainTransaction(IDbContextTransaction transaction, IDatabaseGuard guard) : IDomainTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) =>
        guard.ExecuteAsync(() => transaction.CommitAsync(cancellationToken));

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
