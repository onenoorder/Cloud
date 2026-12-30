using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.AspNetCore.Server;

namespace EpicCloud.Api.Security;

/// <summary>Identifies the caller from the bearer token; makes no authorization decisions.</summary>
public sealed class AuthInterceptor(
    ITokenService tokens,
    IBearerTokenReader reader,
    ILocalRequestDetector localRequests,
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
        bool isLocal = localRequests.IsLocal(context.GetHttpContext());
        accessor.Set(context, token is null ? CallerContext.Anonymous(isLocal) : Validate(token, isLocal));
    }

    private CallerContext Validate(string token, bool isLocal)
    {
        CallerContext result;
        try { result = ToCaller(tokens.ValidateAccessToken(token), isLocal); }
        catch (UnauthenticatedException) { throw InvalidTokenException(); }
        return result;
    }

    private static CallerContext ToCaller(AccessTokenIdentity identity, bool isLocal) =>
        new(true, identity.UserId, identity.Role, isLocal);

    private static RpcException InvalidTokenException() =>
        new(new Status(StatusCode.Unauthenticated, "Invalid or expired token."));
}
