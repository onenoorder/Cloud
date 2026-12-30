using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

public sealed class LoginAuthenticator(IUserRepository users, IPasswordHasher hasher, ILoginTimingEqualizer equalizer, IClock clock) : ILoginAuthenticator
{
    public async Task<User> AuthenticateAsync(LoginDto request, bool isLocalRequest, CancellationToken cancellationToken)
    {
        User? user = await FindUserAsync(request.UserName, cancellationToken);
        LoginOutcome outcome = Evaluate(user, isLocalRequest, VerifyPassword(user, isLocalRequest, request.Password));
        await RecordAsync(user, outcome, cancellationToken);
        return outcome == LoginOutcome.Success ? user! : throw AuthFailures.InvalidCredentials();
    }

    private async Task<User?> FindUserAsync(string name, CancellationToken cancellationToken)
    {
        UserName? userName = ParseOrNull(name);
        return userName is null ? null : await users.FindByUserNameAsync(userName, cancellationToken);
    }

    private static UserName? ParseOrNull(string name)
    {
        UserName? result;
        try
        {
            result = UserName.Create(name);
        }
        catch (ValidationException)
        {
            result = null;
        }

        return result;
    }

    private bool VerifyPassword(User? user, bool isLocalRequest, string password) =>
        user is null || IsRemoteAdmin(user, isLocalRequest) ? equalizer.VerifyAgainstDummy(password) : hasher.Verify(password, user.PasswordHash);

    private static bool IsRemoteAdmin(User user, bool isLocalRequest) => user.IsAdmin && !isLocalRequest;

    private LoginOutcome Evaluate(User? user, bool isLocalRequest, bool passwordValid) =>
        user is null ? LoginOutcome.UnknownUser
        : IsRemoteAdmin(user, isLocalRequest) ? LoginOutcome.RemoteAdmin
        : user.IsLockedOut(clock.UtcNow) ? LoginOutcome.LockedOut
        : passwordValid ? LoginOutcome.Success
        : LoginOutcome.WrongPassword;

    private Task RecordAsync(User? user, LoginOutcome outcome, CancellationToken cancellationToken) => outcome switch
    {
        LoginOutcome.Success => RecordSuccessAsync(user!, cancellationToken),
        LoginOutcome.WrongPassword => RecordFailureAsync(user!, cancellationToken),
        _ => Task.CompletedTask,
    };

    private Task RecordSuccessAsync(User user, CancellationToken cancellationToken)
    {
        user.RegisterSuccessfulLogin();
        return users.UpdateAsync(user, cancellationToken);
    }

    private Task RecordFailureAsync(User user, CancellationToken cancellationToken)
    {
        user.RegisterFailedLogin(clock.UtcNow);
        return users.UpdateAsync(user, cancellationToken);
    }
}
