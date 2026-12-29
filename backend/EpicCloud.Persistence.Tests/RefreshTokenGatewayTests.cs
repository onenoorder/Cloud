using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class RefreshTokenGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task AddAsync_NewToken_CanBeFoundByHash()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder _) = await gateways.SeedOwnerAsync();
        RefreshToken token = TestData.NewToken(user.Id);

        // Act
        await gateways.Tokens.AddAsync(token, default);
        RefreshToken? found = await gateways.Tokens.FindByHashAsync("token-hash", default);

        // Assert
        found.Should().BeEquivalentTo(token);
    }

    [Fact]
    public async Task FindByHashAsync_UnknownHash_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        RefreshToken? found = await gateways.Tokens.FindByHashAsync("missing", default);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task AddAsync_DuplicateHash_ThrowsConflict()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder _) = await gateways.SeedOwnerAsync();
        await gateways.Tokens.AddAsync(TestData.NewToken(user.Id), default);

        // Act
        Func<Task> act = () => gateways.Tokens.AddAsync(TestData.NewToken(user.Id), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task UpdateAsync_RevokedToken_PersistsRevocation()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder _) = await gateways.SeedOwnerAsync();
        RefreshToken token = TestData.NewToken(user.Id);
        await gateways.Tokens.AddAsync(token, default);
        token.Revoke(TestData.Now);

        // Act
        await gateways.Tokens.UpdateAsync(token, default);
        RefreshToken? found = await database.NewGateways().Tokens.FindByHashAsync("token-hash", default);

        // Assert
        found!.RevokedAt.Should().Be(TestData.Now);
    }

    [Fact]
    public async Task RevokeAllAsync_TwoUsers_RevokesOnlyActiveTokensOfThatUser()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? alice, Folder _) = await gateways.SeedOwnerAsync("alice");
        (User? bob, Folder _) = await gateways.SeedOwnerAsync("bob");
        await gateways.Tokens.AddAsync(TestData.NewToken(alice.Id, "a1"), default);
        await gateways.Tokens.AddAsync(TestData.NewToken(bob.Id, "b1"), default);

        // Act
        await gateways.Tokens.RevokeAllAsync(alice.Id, TestData.Now, default);

        // Assert
        (RefreshToken?, RefreshToken?) revoked = (await gateways.Tokens.FindByHashAsync("a1", default), await gateways.Tokens.FindByHashAsync("b1", default));
        (revoked.Item1!.RevokedAt, revoked.Item2!.RevokedAt).Should().Be((TestData.Now, null));
    }
}
