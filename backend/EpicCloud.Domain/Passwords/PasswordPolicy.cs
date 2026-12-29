using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Passwords;

public sealed class PasswordPolicy(ICommonPasswordList commonPasswords) : IPasswordPolicy
{
    public const int MinimumLength = 12;

    public void EnsureAcceptable(string password)
    {
        EnsureLongEnough(password);
        EnsureNotCommon(password);
    }

    private static void EnsureLongEnough(string password)
    {
        if (password.Length < MinimumLength)
        {
            throw new ValidationException($"Password must be at least {MinimumLength} characters long.");
        }
    }

    private void EnsureNotCommon(string password)
    {
        if (commonPasswords.Contains(password))
        {
            throw new ValidationException("Password is too common.");
        }
    }
}
