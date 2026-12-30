using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Services;
using Grpc.Core;

namespace EpicCloud.Api.Security;

public sealed class CallerContextAccessor : ICallerContextAccessor
{
    private const string UserStateKey = "EpicCloud.Caller";

    public ICallerContext Get(ServerCallContext context)
    {
        bool found = context.UserState.TryGetValue(UserStateKey, out object? value);
        return found && value is ICallerContext caller ? caller : CallerContext.Anonymous(false);
    }

    public void Set(ServerCallContext context, ICallerContext caller) =>
        context.UserState[UserStateKey] = caller;
}
