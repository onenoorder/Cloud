using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Support;

public sealed record TestCaller(bool IsAuthenticated, Guid UserId) : ICallerContext
{
    public static TestCaller Authenticated() => new(true, Guid.NewGuid());

    public static TestCaller Anonymous() => new(false, Guid.Empty);
}
