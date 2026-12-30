using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class SessionGatewayTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task AddAsync_NewSession_CanBeFoundByOwner()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        UploadSession session = TestData.NewSession(user.Id, root.Id);

        // Act
        await gateways.Sessions.AddAsync(session, default);
        UploadSession? found = await gateways.Sessions.FindAsync(user.Id, session.Id, default);

        // Assert
        found.Should().BeEquivalentTo(session);
    }

    [Fact]
    public async Task FindAsync_OtherOwner_ReturnsNull()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        UploadSession session = TestData.NewSession(user.Id, root.Id);
        await gateways.Sessions.AddAsync(session, default);

        // Act
        UploadSession? found = await gateways.Sessions.FindAsync(Guid.NewGuid(), session.Id, default);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_AppendedChunk_PersistsReceivedBytes()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        UploadSession session = TestData.NewSession(user.Id, root.Id);
        await gateways.Sessions.AddAsync(session, default);
        session.Append(0, 40);

        // Act
        await gateways.Sessions.UpdateAsync(session, default);
        UploadSession? found = await database.NewGateways().Sessions.FindAsync(user.Id, session.Id, default);

        // Assert
        found!.ReceivedBytes.Should().Be(40);
    }

    [Fact]
    public async Task UpdateAsync_UnknownSession_ThrowsNotFound()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();

        // Act
        Func<Task> act = () => gateways.Sessions.UpdateAsync(TestData.NewSession(Guid.NewGuid(), Guid.NewGuid()), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_OwnSession_RemovesIt()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        UploadSession session = TestData.NewSession(user.Id, root.Id);
        await gateways.Sessions.AddAsync(session, default);

        // Act
        await gateways.Sessions.DeleteAsync(user.Id, session.Id, default);

        // Assert
        (await gateways.Sessions.FindAsync(user.Id, session.Id, default)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_OtherOwner_KeepsSession()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? user, Folder? root) = await gateways.SeedOwnerAsync();
        UploadSession session = TestData.NewSession(user.Id, root.Id);
        await gateways.Sessions.AddAsync(session, default);

        // Act
        await gateways.Sessions.DeleteAsync(Guid.NewGuid(), session.Id, default);

        // Assert
        (await gateways.Sessions.FindAsync(user.Id, session.Id, default)).Should().NotBeNull();
    }

    [Fact]
    public async Task ListIdsByOwnerAsync_SessionsOfTwoOwners_ReturnsOnlyOwnIds()
    {
        // Arrange
        TestGateways gateways = database.NewGateways();
        (User? first, Folder? firstRoot) = await gateways.SeedOwnerAsync("alice");
        (User? second, Folder? secondRoot) = await gateways.SeedOwnerAsync("bob");
        UploadSession own = TestData.NewSession(first.Id, firstRoot.Id);
        await gateways.Sessions.AddAsync(own, default);
        await gateways.Sessions.AddAsync(TestData.NewSession(second.Id, secondRoot.Id), default);

        // Act
        IReadOnlyList<Guid> result = await gateways.Sessions.ListIdsByOwnerAsync(first.Id, default);

        // Assert
        result.Should().Equal(own.Id);
    }
}