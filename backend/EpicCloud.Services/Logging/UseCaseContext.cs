using EpicCloud.Framework.Services;
using EpicCloud.Services.Security;

namespace EpicCloud.Services.Logging;

/// <summary>Non-secret facts about one use case invocation; never carries passwords, tokens or content.</summary>
public sealed record UseCaseContext(string Action, Guid? UserId, Guid? ResourceId)
{
    public static UseCaseContext Anonymous(string action) => new(action, null, null);

    public static UseCaseContext For(ICallerContext caller, string action, Guid? resourceId = null) =>
        new(action, caller.UserIdOrNull(), resourceId);
}
