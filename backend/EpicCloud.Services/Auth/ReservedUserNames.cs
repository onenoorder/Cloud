using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Services.Admin;

namespace EpicCloud.Services.Auth;

/// <summary>The admin account name cannot be registered; it is reported like any taken name.</summary>
internal static class ReservedUserNames
{
    public static void EnsureNotReserved(UserName userName)
    {
        if (userName.Normalized == AdminDefaults.UserName)
        {
            throw new ConflictException("The user name is already taken.");
        }
    }
}
