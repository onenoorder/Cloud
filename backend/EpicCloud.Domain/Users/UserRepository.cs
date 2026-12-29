using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Users;

internal sealed class UserRepository(
    UserRegistrar registrar,
    OwnedResourceFinder finder,
    IUserGateway users,
    IRefreshTokenGateway refreshTokens,
    IClock clock) : IUserRepository
{
    public Task<User> RegisterAsync(UserName userName, string passwordHash, CancellationToken cancellationToken) =>
        registrar.RegisterAsync(userName, passwordHash, cancellationToken);

    public Task<User?> FindByUserNameAsync(UserName userName, CancellationToken cancellationToken) =>
        users.FindByUserNameAsync(userName, cancellationToken);

    public Task<User> GetByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        finder.GetUserAsync(userId, cancellationToken);

    public Task UpdateAsync(User user, CancellationToken cancellationToken) =>
        users.UpdateAsync(user, cancellationToken);

    public Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken) =>
        refreshTokens.AddAsync(token, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        refreshTokens.FindByHashAsync(tokenHash, cancellationToken);

    public Task UpdateRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken) =>
        refreshTokens.UpdateAsync(token, cancellationToken);

    public Task RevokeAllRefreshTokensAsync(Guid userId, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAllAsync(userId, clock.UtcNow, cancellationToken);
}
