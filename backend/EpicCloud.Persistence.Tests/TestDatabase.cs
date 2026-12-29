using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Tests;

/// <summary>Real SQLite database kept alive by one open in-memory connection, migrated with the real migrations.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");

    public TestDatabase()
    {
        connection.Open();
        using EpicCloudDbContext context = NewContext();
        context.Database.Migrate();
    }

    public EpicCloudDbContext NewContext() =>
        new(new DbContextOptionsBuilder<EpicCloudDbContext>().UseSqlite(connection).Options);

    public TestGateways NewGateways() => new(NewContext());

    public void Dispose() => connection.Dispose();
}
