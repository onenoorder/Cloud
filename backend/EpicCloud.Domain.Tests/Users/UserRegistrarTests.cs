using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Passwords;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Domain.Users;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class UserRegistrarTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;
    private readonly UserName userName = UserName.Create("alice");

    [Fact]
    public async Task RegisterAsync_NewName_StoresUserAndRootFolderCreatesDirectoryAndCommits()
    {
        // Arrange

        // Act
        User result = await context.Registrar.RegisterAsync(userName, "hash", token);

        // Assert
        result.QuotaBytes.Should().Be(context.Options.DefaultQuotaBytes);
        await context.Users.Received(1).AddAsync(result, token);
        await context.Folders.Received(1).AddAsync(Arg.Is<Folder>(root => root.IsRoot && root.Id == result.RootFolderId && root.OwnerId == result.Id), token);
        await context.Storage.Received(1).CreateUserRootAsync(result.Id, token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task RegisterAsync_NameTaken_ThrowsConflictWithoutChanges()
    {
        // Arrange
        context.Users.FindByUserNameAsync(userName, token).Returns(new UserBuilder().Build());

        // Act
        Func<Task> act = () => context.Registrar.RegisterAsync(userName, "hash", token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Users.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task RegisterAsync_DiskFails_DoesNotCommit()
    {
        // Arrange
        context.Storage.CreateUserRootAsync(Arg.Any<Guid>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => context.Registrar.RegisterAsync(userName, "hash", token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_NewName_CreatesUnapprovedUser()
    {
        // Arrange

        // Act
        User result = await context.Registrar.RegisterAsync(userName, "hash", token);

        // Assert
        result.StorageApproved.Should().BeFalse();
    }

    [Fact]
    public async Task RegisterAdminAsync_NewName_StoresAdminWithoutRootFolderOrDisk()
    {
        // Arrange

        // Act
        User result = await context.Registrar.RegisterAdminAsync(UserName.Create("admin"), "hash", token);

        // Assert
        result.IsAdmin.Should().BeTrue();
        await context.Users.Received(1).AddAsync(result, token);
        await context.Folders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await context.Storage.DidNotReceiveWithAnyArgs().CreateUserRootAsync(default, default);
    }

    [Fact]
    public async Task RegisterAdminAsync_NameTaken_ThrowsConflictWithoutChanges()
    {
        // Arrange
        context.Users.FindByUserNameAsync(UserName.Create("admin"), token).Returns(new UserBuilder().Build());

        // Act
        Func<Task> act = () => context.Registrar.RegisterAdminAsync(UserName.Create("admin"), "hash", token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Users.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}