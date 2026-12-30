using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Security;
using EpicCloud.Services.Admin;

namespace EpicCloud.Services.Auth;

public sealed class AuthService(
    IUserRepository users,
    IPasswordPolicy passwordPolicy,
    IPasswordHasher hasher,
    ITokenService tokens,
    ILoginAuthenticator loginAuthenticator,
    IAuthTokenIssuer issuer,
    IAdminAccessGuard adminGuard,
    IClock clock) : IAuthService
{
    public async Task<AuthResultDto> RegisterAsync(RegisterDto request, CancellationToken cancellationToken)
    {
        UserName userName = UserName.Create(request.UserName);
        ReservedUserNames.EnsureNotReserved(userName);
        passwordPolicy.EnsureAcceptable(request.Password);
        return await issuer.IssueAsync(await users.RegisterAsync(userName, hasher.Hash(request.Password), cancellationToken), cancellationToken);
    }

    public async Task<AuthResultDto> LoginAsync(ICallerContext caller, LoginDto request, CancellationToken cancellationToken) =>
        await issuer.IssueAsync(await loginAuthenticator.AuthenticateAsync(request, caller.IsLocalRequest, cancellationToken), cancellationToken);

    public async Task<AuthResultDto> RefreshTokenAsync(ICallerContext caller, RefreshTokenDto request, CancellationToken cancellationToken)
    {
        RefreshToken token = await FindActiveTokenAsync(request.RefreshToken, cancellationToken);
        User user = await users.GetByIdAsync(token.UserId, cancellationToken);
        adminGuard.EnsureLocalWhenAdmin(user, caller);
        await RevokeAsync(token, cancellationToken);
        return await issuer.IssueAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(LogoutDto request, CancellationToken cancellationToken) =>
        await RevokeIfFoundAsync(await FindTokenAsync(request.RefreshToken, cancellationToken), cancellationToken);

    public async Task ChangePasswordAsync(ICallerContext caller, ChangePasswordDto request, CancellationToken cancellationToken)
    {
        User user = await GetLocalCallerAsync(caller, cancellationToken);
        EnsureCurrentPasswordMatches(user, request.CurrentPassword);
        passwordPolicy.EnsureAcceptable(request.NewPassword);
        user.ChangePasswordHash(hasher.Hash(request.NewPassword));
        await PersistNewPasswordAsync(user, cancellationToken);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(ICallerContext caller, CancellationToken cancellationToken)
    {
        User user = await GetLocalCallerAsync(caller, cancellationToken);
        return new CurrentUserDto(user.UserName.Value, user.Role, user.StorageApproved, user.MustChangePassword);
    }

    private async Task<User> GetLocalCallerAsync(ICallerContext caller, CancellationToken cancellationToken)
    {
        User user = await users.GetByIdAsync(caller.RequireUserId(), cancellationToken);
        adminGuard.EnsureLocalWhenAdmin(user, caller);
        return user;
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
            throw new ValidationException("The current password is incorrect.");
        }
    }

    private async Task PersistNewPasswordAsync(User user, CancellationToken cancellationToken)
    {
        await users.UpdateAsync(user, cancellationToken);
        await users.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
    }
}
