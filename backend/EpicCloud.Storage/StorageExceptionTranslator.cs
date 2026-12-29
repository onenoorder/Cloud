using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage;

/// <summary>Boundary that wraps file system exceptions into EpicCloud exceptions with the original as inner exception.</summary>
public sealed class StorageExceptionTranslator
{
    public async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) when (IsFileSystemFailure(ex)) { throw Translate(ex); }
    }

    public async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (IsFileSystemFailure(ex)) { throw Translate(ex); }
    }

    public Task Run(Action action) => RunAsync(() => { action(); return Task.CompletedTask; });

    public Task<T> Run<T>(Func<T> function) => RunAsync(() => Task.FromResult(function()));

    private static bool IsFileSystemFailure(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException;

    private static EpicCloudException Translate(Exception ex) => ex switch
    {
        FileNotFoundException or DirectoryNotFoundException => new NotFoundException("resource not found", ex),
        _ => new StorageException("storage operation failed", ex),
    };
}
