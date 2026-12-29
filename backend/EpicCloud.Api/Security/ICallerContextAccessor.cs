using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Services;
using Grpc.Core;

namespace EpicCloud.Api.Security;

public interface ICallerContextAccessor
{
    ICallerContext Get(ServerCallContext context);

    void Set(ServerCallContext context, ICallerContext caller);
}
