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

public sealed class DatabaseMigratorTests
{
    [Fact]
    public async Task MigrateAsync_EmptyDatabase_AppliesInitialMigration()
    {
        // Arrange
        using SqliteConnection connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using EpicCloudDbContext context = new EpicCloudDbContext(new DbContextOptionsBuilder<EpicCloudDbContext>().UseSqlite(connection).Options);
        DatabaseMigrator migrator = new DatabaseMigrator(context, new DatabaseGuard(context));

        // Act
        await migrator.MigrateAsync(default);

        // Assert
        (await context.Database.GetAppliedMigrationsAsync()).Should().ContainSingle(name => name.EndsWith("InitialCreate"));
    }

    [Fact]
    public async Task MigrateAsync_UnreachableDatabase_ThrowsStorageWithInner()
    {
        // Arrange
        await using EpicCloudDbContext context = new EpicCloudDbContext(new DbContextOptionsBuilder<EpicCloudDbContext>().UseSqlite("Data Source=missing-dir/x.db;Mode=ReadOnly").Options);
        DatabaseMigrator migrator = new DatabaseMigrator(context, new DatabaseGuard(context));

        // Act
        Func<Task> act = () => migrator.MigrateAsync(default);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.InnerException.Should().NotBeNull();
    }
}
