using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Security;

namespace EpicCloud.Services.Auth;

public sealed class AuthService(
    IUserRepository users,
    IPasswordPolicy passwordPolicy,
    IPasswordHasher hasher,
    ITokenService tokens,
    ILoginAuthenticator loginAuthenticator,
    IAuthTokenIssuer issuer,
    IClock clock) : IAuthService
{
    public async Task<AuthResultDto> RegisterAsync(RegisterDto request, CancellationToken cancellationToken)
    {
        passwordPolicy.EnsureAcceptable(request.Password);
        User user = await users.RegisterAsync(UserName.Create(request.UserName), hasher.Hash(request.Password), cancellationToken);
        return await issuer.IssueAsync(user, cancellationToken);
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto request, CancellationToken cancellationToken) =>
        await issuer.IssueAsync(await loginAuthenticator.AuthenticateAsync(request, cancellationToken), cancellationToken);

    public async Task<AuthResultDto> RefreshTokenAsync(RefreshTokenDto request, CancellationToken cancellationToken)
    {
        RefreshToken token = await FindActiveTokenAsync(request.RefreshToken, cancellationToken);
        await RevokeAsync(token, cancellationToken);
        return await issuer.IssueAsync(await users.GetByIdAsync(token.UserId, cancellationToken), cancellationToken);
    }

    public async Task LogoutAsync(LogoutDto request, CancellationToken cancellationToken) =>
        await RevokeIfFoundAsync(await FindTokenAsync(request.RefreshToken, cancellationToken), cancellationToken);

    public async Task ChangePasswordAsync(ICallerContext caller, ChangePasswordDto request, CancellationToken cancellationToken)
    {
        User user = await users.GetByIdAsync(caller.RequireUserId(), cancellationToken);
        EnsureCurrentPasswordMatches(user, request.CurrentPassword);
        passwordPolicy.EnsureAcceptable(request.NewPassword);
        user.ChangePasswordHash(hasher.Hash(request.NewPassword));
        await PersistNewPasswordAsync(user, cancellationToken);
    }

    private Task<RefreshToken?> FindTokenAsync(string token, CancellationToken cancellationToken) =>
        users.FindRefreshTokenAsync(tokens.HashRefreshToken(token), cancellationToken);

    private async Task<RefreshToken> FindActiveTokenAsync(string token, CancellationToken cancellationToken)
    {
        RefreshToken? found = await FindTokenAsync(token, cancellationToken);
        return found is not null && found.IsActive(clock.UtcNow) ? found : throw AuthFailures.InvalidCredentials();
    }

    private Task RevokeIfFoundAsync(RefreshToken? token, CancellationToken cancellationToken) =>
        token is null ? Task.CompletedTask : RevokeAsync(token, cancellationToken);

    private Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        token.Revoke(clock.UtcNow);
        return users.UpdateRefreshTokenAsync(token, cancellationToken);
    }

    private void EnsureCurrentPasswordMatches(User user, string currentPassword)
    {
        if (!hasher.Verify(currentPassword, user.PasswordHash))
        {
            throw AuthFailures.InvalidCredentials();
        }
    }

    private async Task PersistNewPasswordAsync(User user, CancellationToken cancellationToken)
    {
        await users.UpdateAsync(user, cancellationToken);
        await users.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
    }
}
