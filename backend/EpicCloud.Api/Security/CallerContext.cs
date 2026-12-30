using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;

namespace EpicCloud.Api.Security;

public sealed class CallerContext(bool isAuthenticated, Guid userId, UserRole role, bool isLocalRequest) : ICallerContext
{
    public static CallerContext Anonymous(bool isLocalRequest) => new(false, Guid.Empty, UserRole.User, isLocalRequest);

    public bool IsAuthenticated { get; } = isAuthenticated;

    public Guid UserId { get; } = userId;

    public UserRole Role { get; } = role;

    public bool IsLocalRequest { get; } = isLocalRequest;
}
