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

public sealed class AddPersistenceTests : IDisposable
{
    private readonly string directory = Path.Combine(AppContext.BaseDirectory, "di-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, true);
    }

    [Fact]
    public async Task AddPersistence_ConfiguredPath_MigratesAndStoresThroughGateways()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Persistence:DatabasePath"] = Path.Combine(directory, "sub", "app.db") })
            .Build();
        await using ServiceProvider provider = new ServiceCollection().AddPersistence(configuration).BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        User user = TestData.NewUser();

        // Act
        await scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>().MigrateAsync(default);
        await scope.ServiceProvider.GetRequiredService<IUserGateway>().AddAsync(user, default);

        // Assert
        (await scope.ServiceProvider.GetRequiredService<IUserGateway>().FindByIdAsync(user.Id, default)).Should().NotBeNull();
    }
}
