using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Api.Errors;

/// <summary>Outermost interceptor: translates domain exceptions to RpcException. Details are only logged.</summary>
public sealed class ExceptionMappingInterceptor(
    IExceptionStatusMapper mapper,
    ILogger<ExceptionMappingInterceptor> logger) : Interceptor
{
    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation) =>
        GuardAsync(() => continuation(request, context), context);

    public override Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation) =>
        RunGuardedAsync(() => continuation(request, responseStream, context), context);

    private async Task<T> GuardAsync<T>(Func<Task<T>> call, ServerCallContext context)
    {
        T? result = default(T)!;
        await RunGuardedAsync(async () => result = await call(), context);
        return result;
    }

    private async Task RunGuardedAsync(Func<Task> call, ServerCallContext context)
    {
        try { await call(); }
        catch (Exception ex) when (ex is not RpcException) { throw Translate(ex, context); }
    }

    private RpcException Translate(Exception exception, ServerCallContext context)
    {
        Log(exception, context.Method);
        return mapper.ToRpcException(exception);
    }

    private void Log(Exception exception, string method)
    {
        if (mapper.IsInternal(exception)) logger.LogError(exception, "Unhandled error in {Method}", method);
        else logger.LogInformation("Call {Method} failed with {ExceptionType}", method, exception.GetType().Name);
    }
}
