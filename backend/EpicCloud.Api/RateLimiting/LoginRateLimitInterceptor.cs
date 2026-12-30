using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.RateLimiting;

public sealed class LoginRateLimitInterceptor(ILoginRateLimiter limiter, IClientAddressResolver resolver, IOptions<ApiOptions> options) : Interceptor
{
    public const string LoginMethod = "/epiccloud.AuthService/Login";
    public const string AdminServicePrefix = "/epiccloud.AdminService/";

    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        Enforce(context);
        return continuation(request, context);
    }

    private void Enforce(ServerCallContext context)
    {
        if (context.Method == LoginMethod) RejectWhenExceeded(limiter.TryAcquire(resolver.Resolve(context)));
        else if (context.Method.StartsWith(AdminServicePrefix, StringComparison.Ordinal)) RejectWhenExceeded(TryAcquireAdminCall(context));
    }

    private bool TryAcquireAdminCall(ServerCallContext context) =>
        limiter.TryAcquire("admin:" + resolver.Resolve(context), options.Value.RateLimit.AdminCalls);

    private static void RejectWhenExceeded(bool acquired)
    {
        if (!acquired) throw TooManyAttempts();
    }

    private static RpcException TooManyAttempts() =>
        new(new Status(StatusCode.ResourceExhausted, "Too many attempts. Try again later."));
}
