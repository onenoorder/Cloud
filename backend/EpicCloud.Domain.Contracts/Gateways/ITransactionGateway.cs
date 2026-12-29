using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

public interface ITransactionGateway
{
    Task<IDomainTransaction> BeginAsync(CancellationToken cancellationToken);
}
