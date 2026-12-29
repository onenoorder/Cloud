using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;

namespace EpicCloud.Api.Errors;

public interface IExceptionStatusMapper
{
    StatusCode MapStatusCode(Exception exception);

    bool IsInternal(Exception exception);

    RpcException ToRpcException(Exception exception);
}
