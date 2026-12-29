using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Infrastructure;

public sealed class DatabaseGuard(EpicCloudDbContext context) : IDatabaseGuard
{
    private const int UniqueConstraintError = 2067;

    private const int PrimaryKeyConstraintError = 1555;

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        T result;
        try
        {
            result = await action();
        }
        catch (Exception exception) when (IsDatabaseFailure(exception))
        {
            throw Translate(exception);
        }

        return result;
    }

    public async Task ExecuteAsync(Func<Task> action) =>
        await ExecuteAsync(async () =>
        {
            await action();
            return true;
        });

    private static bool IsDatabaseFailure(Exception exception) =>
        exception is DbUpdateException or SqliteException or InvalidOperationException;

    private static bool IsUniqueViolation(Exception exception) =>
        (exception as SqliteException ?? exception.InnerException as SqliteException)?.SqliteExtendedErrorCode is UniqueConstraintError or PrimaryKeyConstraintError;

    private EpicCloudException Translate(Exception exception)
    {
        context.ChangeTracker.Clear();
        return IsUniqueViolation(exception) ? new ConflictException("The resource conflicts with an existing one.", exception) : new StorageException("The database operation failed.", exception);
    }
}
