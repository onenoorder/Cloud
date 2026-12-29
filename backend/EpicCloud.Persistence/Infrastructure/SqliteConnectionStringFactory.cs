using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace EpicCloud.Persistence.Infrastructure;

public sealed class SqliteConnectionStringFactory(IOptions<PersistenceOptions> options) : ISqliteConnectionStringFactory
{
    public string Create()
    {
        string path = options.Value.DatabasePath;
        EnsureDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        return new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();
    }

    private static void EnsureDirectory(string? directory)
    {
        try
        {
            Directory.CreateDirectory(directory ?? ".");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StorageException("The database directory could not be created.", exception);
        }
    }
}
