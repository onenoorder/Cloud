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

public sealed class DatabaseGuardTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task ExecuteAsync_UniqueConstraintFailure_ThrowsConflictWithInner()
    {
        // Arrange
        DatabaseGuard guard = new DatabaseGuard(database.NewContext());
        SqliteException failure = new SqliteException("UNIQUE constraint failed", 19, 2067);

        // Act
        Func<Task<int>> act = () => guard.ExecuteAsync(() => Task.FromException<int>(new DbUpdateException("failed", failure)));

        // Assert
        (await act.Should().ThrowAsync<ConflictException>()).Which.InnerException.Should().BeOfType<DbUpdateException>();
    }

    [Fact]
    public async Task ExecuteAsync_OtherSqliteFailure_ThrowsStorageWithInnerAndNoDetails()
    {
        // Arrange
        DatabaseGuard guard = new DatabaseGuard(database.NewContext());
        SqliteException failure = new SqliteException("secret-detail", 1);

        // Act
        Func<Task> act = () => guard.ExecuteAsync(() => Task.FromException(failure));

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.Should().Match<StorageException>(e => e.InnerException == failure && !e.Message.Contains("secret"));
    }

    [Fact]
    public async Task ExecuteAsync_UnrelatedException_IsNotWrapped()
    {
        // Arrange
        DatabaseGuard guard = new DatabaseGuard(database.NewContext());

        // Act
        Func<Task> act = () => guard.ExecuteAsync(() => Task.FromException(new TimeoutException()));

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task ExecuteAsync_Success_ReturnsResult()
    {
        // Arrange
        DatabaseGuard guard = new DatabaseGuard(database.NewContext());

        // Act
        int result = await guard.ExecuteAsync(() => Task.FromResult(42));

        // Assert
        result.Should().Be(42);
    }
}
