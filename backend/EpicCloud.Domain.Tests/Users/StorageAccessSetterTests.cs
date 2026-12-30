using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class StorageAccessSetterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task SetAsync_Grant_UpdatesUserAndKeepsUploadSessions()
    {
        // Arrange
        User user = context.AddUnapprovedUser();
        context.Files.SumSizeAsync(user.Id, token).Returns(7);

        // Act
        UserUsage result = await context.AccessSetter.SetAsync(user.Id, true, token);

        // Assert
        result.Should().Be(new UserUsage(user, 7));
        user.StorageApproved.Should().BeTrue();
        await context.Users.Received(1).UpdateAsync(user, token);
        await context.Storage.DidNotReceiveWithAnyArgs().DiscardUploadAsync(default, default);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task SetAsync_Revoke_RemovesOpenUploadSessionsAndPartFiles()
    {
        // Arrange
        User user = context.AddUser(100);
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        context.Sessions.ListIdsByOwnerAsync(user.Id, token).Returns([first, second]);

        // Act
        await context.AccessSetter.SetAsync(user.Id, false, token);

        // Assert
        user.StorageApproved.Should().BeFalse();
        await context.Sessions.Received(1).DeleteAsync(user.Id, first, token);
        await context.Sessions.Received(1).DeleteAsync(user.Id, second, token);
        await context.Storage.Received(1).DiscardUploadAsync(first, token);
        await context.Storage.Received(1).DiscardUploadAsync(second, token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task SetAsync_Revoke_DiskFailureDoesNotCommit()
    {
        // Arrange
        User user = context.AddUser(100);
        context.Sessions.ListIdsByOwnerAsync(user.Id, token).Returns([Guid.NewGuid()]);
        context.Storage.DiscardUploadAsync(Arg.Any<Guid>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task<UserUsage>> act = () => context.AccessSetter.SetAsync(user.Id, false, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task<UserUsage>> act = () => context.AccessSetter.SetAsync(Guid.NewGuid(), true, token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task SetAsync_AdminAccount_ThrowsPermissionDeniedWithoutChanges()
    {
        // Arrange
        User admin = new UserBuilder().AsAdmin().Build();
        context.Users.FindByIdAsync(admin.Id, token).Returns(admin);

        // Act
        Func<Task<UserUsage>> act = () => context.AccessSetter.SetAsync(admin.Id, true, token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}
