using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Gateways;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EpicCloud.Persistence.Gateways;

public sealed class TransactionGateway(EpicCloudDbContext context, IDatabaseGuard guard) : ITransactionGateway
{
    public Task<IDomainTransaction> BeginAsync(CancellationToken cancellationToken) =>
        guard.ExecuteAsync<IDomainTransaction>(async () => new DomainTransaction(await context.Database.BeginTransactionAsync(cancellationToken), guard));
}
