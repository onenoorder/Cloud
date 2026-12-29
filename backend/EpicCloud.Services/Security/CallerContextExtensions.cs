using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Security;

internal static class CallerContextExtensions
{
    public static Guid RequireUserId(this ICallerContext caller) =>
        caller.IsAuthenticated ? caller.UserId : throw new UnauthenticatedException("authentication required");

    public static Guid? UserIdOrNull(this ICallerContext caller) =>
        caller.IsAuthenticated ? caller.UserId : null;
}
