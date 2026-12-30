using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class UploadStarterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private UploadStarter Sut => new(context.Approval, context.Finder, context.Names, context.Quota, context.Sessions, context.Clock, context.Options);

    [Fact]
    public async Task StartAsync_ValidRequest_StoresSessionExpiringAfterConfiguredLifetime()
    {
        // Arrange
        context.AddUser(100);

        // Act
        UploadSession result = await Sut.StartAsync(context.OwnerId, context.Root.Id, ItemName.Create("a.bin"), FileSize.Create(10), "text/plain", token);

        // Assert
        result.ExpiresAt.Should().Be(TestClock.Now + context.Options.UploadSessionLifetime);
        await context.Sessions.Received(1).AddAsync(result, token);
    }

    [Fact]
    public async Task StartAsync_UnknownFolder_ThrowsNotFound()
    {
        // Arrange
        context.AddUser(100);

        // Act
        Func<Task> act = () => Sut.StartAsync(context.OwnerId, Guid.NewGuid(), ItemName.Create("a.bin"), FileSize.Create(10), "text/plain", token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task StartAsync_NameTaken_ThrowsConflict()
    {
        // Arrange
        context.AddUser(100);
        context.Folders.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => Sut.StartAsync(context.OwnerId, context.Root.Id, ItemName.Create("a.bin"), FileSize.Create(10), "text/plain", token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task StartAsync_QuotaExceeded_ThrowsQuotaExceededWithoutSession()
    {
        // Arrange
        context.AddUser(5);

        // Act
        Func<Task> act = () => Sut.StartAsync(context.OwnerId, context.Root.Id, ItemName.Create("a.bin"), FileSize.Create(10), "text/plain", token);

        // Assert
        await act.Should().ThrowAsync<QuotaExceededException>();
        await context.Sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task StartAsync_UnapprovedUser_ThrowsPermissionDeniedWithoutSession()
    {
        // Arrange
        context.AddUnapprovedUser();

        // Act
        Func<Task> act = () => Sut.StartAsync(context.OwnerId, context.Root.Id, ItemName.Create("a.bin"), FileSize.Create(10), "text/plain", token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}