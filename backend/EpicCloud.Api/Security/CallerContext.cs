using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Services;

namespace EpicCloud.Api.Security;

public sealed class CallerContext(bool isAuthenticated, Guid userId) : ICallerContext
{
    public static CallerContext Anonymous { get; } = new(false, Guid.Empty);

    public bool IsAuthenticated { get; } = isAuthenticated;

    public Guid UserId { get; } = userId;
}
