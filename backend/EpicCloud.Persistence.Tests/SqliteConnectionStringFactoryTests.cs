using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EpicCloud.Persistence.Tests;

public sealed class SqliteConnectionStringFactoryTests : IDisposable
{
    private readonly string directory = Path.Combine(AppContext.BaseDirectory, "db-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Create_MissingDirectory_CreatesItAndEnablesForeignKeys()
    {
        // Arrange
        SqliteConnectionStringFactory factory = FactoryFor(Path.Combine(directory, "nested", "app.db"));

        // Act
        string connectionString = factory.Create();

        // Assert
        (Directory.Exists(Path.Combine(directory, "nested")), connectionString.Contains("Foreign Keys=True")).Should().Be((true, true));
    }

    [Fact]
    public void Create_ParentIsAFile_ThrowsStorageWithInner()
    {
        // Arrange
        Directory.CreateDirectory(directory);
        string blocker = Path.Combine(directory, "blocker");
        File.WriteAllText(blocker, "x");
        SqliteConnectionStringFactory factory = FactoryFor(Path.Combine(blocker, "app.db"));

        // Act
        Func<string> act = () => factory.Create();

        // Assert
        act.Should().Throw<StorageException>().Which.InnerException.Should().NotBeNull();
    }

    [Fact]
    public void Options_Default_PointsToDataDirectory()
    {
        // Arrange
        PersistenceOptions options = new PersistenceOptions();

        // Act
        string path = options.DatabasePath;

        // Assert
        path.Should().Be("/data/db/epiccloud.db");
    }

    private static SqliteConnectionStringFactory FactoryFor(string path) =>
        new(Options.Create(new PersistenceOptions { DatabasePath = path }));
}
