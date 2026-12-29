using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Gateways;

public interface IRefreshTokenGateway
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);

    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task UpdateAsync(RefreshToken token, CancellationToken cancellationToken);

    Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);
}
