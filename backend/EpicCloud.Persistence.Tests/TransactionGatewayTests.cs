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

public sealed class TransactionGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task CommitAsync_AfterAdd_KeepsChanges()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();
        await using IDomainTransaction transaction = await gateways.Transactions.BeginAsync(default);
        await gateways.Users.AddAsync(user, default);

        // Act
        await transaction.CommitAsync(default);

        // Assert
        (await database.NewGateways().Users.FindByIdAsync(user.Id, default)).Should().NotBeNull();
    }

    [Fact]
    public async Task DisposeAsync_WithoutCommit_RollsBackChanges()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        User user = TestData.NewUser();
        IDomainTransaction transaction = await gateways.Transactions.BeginAsync(default);
        await gateways.Users.AddAsync(user, default);

        // Act
        await transaction.DisposeAsync();

        // Assert
        (await database.NewGateways().Users.FindByIdAsync(user.Id, default)).Should().BeNull();
    }

    [Fact]
    public async Task BeginAsync_TransactionAlreadyOpen_ThrowsStorageExceptionWithInner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await using IDomainTransaction transaction = await gateways.Transactions.BeginAsync(default);

        // Act
        Func<Task<IDomainTransaction>> act = () => gateways.Transactions.BeginAsync(default);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.InnerException.Should().NotBeNull();
    }

    [Fact]
    public async Task CommitAsync_Twice_ThrowsStorageException()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        await using IDomainTransaction transaction = await gateways.Transactions.BeginAsync(default);
        await transaction.CommitAsync(default);

        // Act
        Func<Task> act = () => transaction.CommitAsync(default);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
    }
}
