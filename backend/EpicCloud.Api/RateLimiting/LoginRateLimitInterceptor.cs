using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace EpicCloud.Api.RateLimiting;

public sealed class LoginRateLimitInterceptor(ILoginRateLimiter limiter, IClientAddressResolver resolver) : Interceptor
{
    public const string LoginMethod = "/epiccloud.AuthService/Login";

    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        Enforce(context);
        return continuation(request, context);
    }

    private void Enforce(ServerCallContext context)
    {
        if (context.Method == LoginMethod) RejectWhenExceeded(context);
    }

    private void RejectWhenExceeded(ServerCallContext context)
    {
        if (!limiter.TryAcquire(resolver.Resolve(context))) throw TooManyAttempts();
    }

    private static RpcException TooManyAttempts() =>
        new(new Status(StatusCode.ResourceExhausted, "Too many login attempts. Try again later."));
}
