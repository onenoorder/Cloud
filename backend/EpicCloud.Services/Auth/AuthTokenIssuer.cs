using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

public sealed class AuthTokenIssuer(IUserRepository users, ITokenService tokens, IClock clock, DomainOptions options) : IAuthTokenIssuer
{
    public async Task<AuthResultDto> IssueAsync(User user, CancellationToken cancellationToken)
    {
        AccessToken access = tokens.CreateAccessToken(user.Id, user.Role);
        RefreshTokenPair refresh = tokens.CreateRefreshToken();
        await users.AddRefreshTokenAsync(RefreshToken.Issue(user.Id, refresh.TokenHash, clock.UtcNow + options.RefreshTokenLifetime), cancellationToken);
        return new AuthResultDto(access.Value, refresh.Token, access.ExpiresAt, user.UserName.Value, user.Role, user.StorageApproved, user.MustChangePassword);
    }
}
