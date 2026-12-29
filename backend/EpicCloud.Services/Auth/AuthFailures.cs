using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Services.Auth;

/// <summary>One generic message for every credential failure so callers cannot tell whether a user exists.</summary>
internal static class AuthFailures
{
    public static UnauthenticatedException InvalidCredentials(Exception? inner = null) =>
        new("invalid credentials", inner);
}
