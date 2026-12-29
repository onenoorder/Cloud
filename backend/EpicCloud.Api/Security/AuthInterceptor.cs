using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace EpicCloud.Api.Security;

/// <summary>Identifies the caller from the bearer token; makes no authorization decisions.</summary>
public sealed class AuthInterceptor(
    ITokenService tokens,
    IBearerTokenReader reader,
    ICallerContextAccessor accessor) : Interceptor
{
    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        Authenticate(context);
        return continuation(request, context);
    }

    public override Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        Authenticate(context);
        return continuation(request, responseStream, context);
    }

    private void Authenticate(ServerCallContext context)
    {
        string? token = reader.Read(context.RequestHeaders);
        accessor.Set(context, token is null ? CallerContext.Anonymous : Validate(token));
    }

    private CallerContext Validate(string token)
    {
        CallerContext result;
        try { result = new CallerContext(true, tokens.ValidateAccessToken(token)); }
        catch (UnauthenticatedException) { throw InvalidTokenException(); }
        return result;
    }

    private static RpcException InvalidTokenException() =>
        new(new Status(StatusCode.Unauthenticated, "Invalid or expired token."));
}
