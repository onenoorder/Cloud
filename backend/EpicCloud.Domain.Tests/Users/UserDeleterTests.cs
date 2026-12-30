using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class UserDeleterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    [Fact]
    public async Task DeleteAsync_RegularUser_RemovesDatabaseRowsAndDiskDataThenCommits()
    {
        // Arrange
        User user = context.AddUser(100);
        IReadOnlyList<Guid> pending = [Guid.NewGuid()];
        context.Sessions.ListIdsByOwnerAsync(user.Id, token).Returns(pending);

        // Act
        await context.UserDeleter.DeleteAsync(user.Id, token);

        // Assert
        await context.Users.Received(1).DeleteAsync(user.Id, token);
        await context.Storage.Received(1).DeleteUserRootAsync(user.Id, pending, token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task DeleteAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        User user = context.AddUser(100);
        context.Storage.DeleteUserRootAsync(user.Id, Arg.Any<IReadOnlyCollection<Guid>>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.UserDeleter.DeleteAsync(user.Id, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_AdminAccount_ThrowsPermissionDeniedWithoutChanges()
    {
        // Arrange
        User admin = new UserBuilder().AsAdmin().Build();
        context.Users.FindByIdAsync(admin.Id, token).Returns(admin);

        // Act
        Func<Task> act = () => context.UserDeleter.DeleteAsync(admin.Id, token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Users.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
        await context.Storage.DidNotReceiveWithAnyArgs().DeleteUserRootAsync(default, default!, default);
    }

    [Fact]
    public async Task DeleteAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.UserDeleter.DeleteAsync(Guid.NewGuid(), token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
