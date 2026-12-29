using System.Diagnostics;
using EpicCloud.Framework.Exceptions;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Logging;

public sealed class UseCaseLogger(ILogger logger) : IUseCaseLogger
{
    private const string Template = "UseCase {Action} user={UserId} resource={ResourceId} result={Result} errorCode={ErrorCode} durationMs={DurationMs}";

    public Task RunAsync(UseCaseContext context, Func<Task> useCase) => LogAsync(context, useCase);

    public async Task<T> RunAsync<T>(UseCaseContext context, Func<Task<T>> useCase)
    {
        T result = default!;
        await LogAsync(context, async () => result = await useCase());
        return result;
    }

    private async Task LogAsync(UseCaseContext context, Func<Task> useCase)
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            await useCase();
            logger.LogInformation(Template, context.Action, context.UserId, context.ResourceId, "success", null, ElapsedMs(start));
        }
        catch (Exception exception)
        {
            logger.LogWarning(Template, context.Action, context.UserId, context.ResourceId, "failure", ErrorCodeOf(exception), ElapsedMs(start));
            throw;
        }
    }

    private static double ElapsedMs(long start) => Stopwatch.GetElapsedTime(start).TotalMilliseconds;

    private static string ErrorCodeOf(Exception exception) =>
        exception is EpicCloudException known ? known.ErrorCode : "internal";
}
