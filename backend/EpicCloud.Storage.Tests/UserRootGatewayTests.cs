using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class UserRootGatewayTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task DeleteUserRootAsync_UserWithFilesAndPendingUploads_RemovesDirectoryAndPartFiles()
    {
        // Arrange
        Guid pending = Guid.NewGuid();
        _fx.WithFile("data", "Docs", "a.txt").WithPart(pending, "partial");

        // Act
        await _fx.Gateway.DeleteUserRootAsync(_fx.UserId, [pending], default);

        // Assert
        Directory.Exists(_fx.UserRoot).Should().BeFalse();
        File.Exists(_fx.PartPath(pending)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteUserRootAsync_OtherUsersDataAndParts_StaysUntouched()
    {
        // Arrange
        Guid foreignPart = Guid.NewGuid();
        Guid otherUser = Guid.NewGuid();
        Directory.CreateDirectory(Path.Combine(_fx.Root, otherUser.ToString("D")));
        _fx.WithUserRoot().WithPart(foreignPart, "x");

        // Act
        await _fx.Gateway.DeleteUserRootAsync(_fx.UserId, [], default);

        // Assert
        Directory.Exists(Path.Combine(_fx.Root, otherUser.ToString("D"))).Should().BeTrue();
        File.Exists(_fx.PartPath(foreignPart)).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteUserRootAsync_NothingOnDisk_Succeeds()
    {
        // Arrange

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteUserRootAsync(_fx.UserId, [Guid.NewGuid()], default);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteUserRootAsync_EmptyOwnerId_ThrowsValidationAndKeepsStorageRoot()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteUserRootAsync(Guid.Empty, [], default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        Directory.Exists(_fx.UserRoot).Should().BeTrue();
    }

    [SymlinkFact]
    public async Task DeleteUserRootAsync_UserRootIsSymlink_ThrowsValidationAndKeepsTarget()
    {
        // Arrange
        string target = Path.Combine(_fx.Root, "elsewhere");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "keep.txt"), "keep");
        Directory.CreateSymbolicLink(_fx.UserRoot, target);

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteUserRootAsync(_fx.UserId, [], default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        File.Exists(Path.Combine(target, "keep.txt")).Should().BeTrue();
    }

    [Fact]
    public void ResolveUserRoot_ValidOwner_ReturnsDirectChildOfStorageRoot()
    {
        // Arrange

        // Act
        string path = _fx.Resolver.ResolveUserRoot(_fx.UserId);

        // Assert
        path.Should().Be(_fx.UserRoot);
    }
}
