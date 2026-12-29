using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class FileGatewayTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task OpenReadAsync_ExistingFile_ReturnsReadOnlySequentialStream()
    {
        // Arrange
        _fx.WithFile("hello", "Docs", "a b.txt");

        // Act
        await using Stream stream = await _fx.Gateway.OpenReadAsync(_fx.Loc("Docs"), "a b.txt", default);
        string content = await new StreamReader(stream).ReadToEndAsync();

        // Assert
        content.Should().Be("hello");
        stream.CanWrite.Should().BeFalse();
    }

    [Fact]
    public async Task OpenReadAsync_Missing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithFolder("Docs");

        // Act
        Func<Task<Stream>> act = () => _fx.Gateway.OpenReadAsync(_fx.Loc("Docs"), "x.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task OpenReadAsync_OtherUser_ThrowsNotFound()
    {
        // Arrange
        _fx.WithFile("secret", "a.txt");

        // Act
        Func<Task<Stream>> act = () => _fx.Gateway.OpenReadAsync(_fx.LocOf(Guid.NewGuid()), "a.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../a.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\boot.ini")]
    public async Task OpenReadAsync_TraversalFileName_ThrowsValidation(string name)
    {
        // Arrange
        _fx.WithFile("x", "a.txt");

        // Act
        Func<Task<Stream>> act = () => _fx.Gateway.OpenReadAsync(_fx.Loc(), name, default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task RenameFileAsync_Valid_KeepsContentUnderNewName()
    {
        // Arrange
        _fx.WithFile("data", "a.txt");

        // Act
        await _fx.Gateway.RenameFileAsync(_fx.Loc(), "a.txt", "b.txt", default);

        // Assert
        File.ReadAllText(_fx.UserPath("b.txt")).Should().Be("data");
        File.Exists(_fx.UserPath("a.txt")).Should().BeFalse();
    }

    [Fact]
    public async Task RenameFileAsync_TargetExists_ThrowsConflictAndKeepsBoth()
    {
        // Arrange
        _fx.WithFile("one", "a.txt").WithFile("two", "b.txt");

        // Act
        Func<Task> act = () => _fx.Gateway.RenameFileAsync(_fx.Loc(), "a.txt", "b.txt", default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        File.ReadAllText(_fx.UserPath("b.txt")).Should().Be("two");
    }

    [Fact]
    public async Task RenameFileAsync_Missing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.RenameFileAsync(_fx.Loc(), "a.txt", "b.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task MoveFileAsync_Valid_MovesFile()
    {
        // Arrange
        _fx.WithFile("data", "a.txt").WithFolder("Target");

        // Act
        await _fx.Gateway.MoveFileAsync(_fx.Loc(), "a.txt", _fx.Loc("Target"), default);

        // Assert
        File.ReadAllText(_fx.UserPath("Target", "a.txt")).Should().Be("data");
        File.Exists(_fx.UserPath("a.txt")).Should().BeFalse();
    }

    [Fact]
    public async Task MoveFileAsync_TargetExists_ThrowsConflict()
    {
        // Arrange
        _fx.WithFile("one", "a.txt").WithFile("two", "Target", "a.txt");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFileAsync(_fx.Loc(), "a.txt", _fx.Loc("Target"), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task MoveFileAsync_TargetFolderMissing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithFile("one", "a.txt");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFileAsync(_fx.Loc(), "a.txt", _fx.Loc("Nope"), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteFileAsync_Existing_RemovesFile()
    {
        // Arrange
        _fx.WithFile("data", "a.txt");

        // Act
        await _fx.Gateway.DeleteFileAsync(_fx.Loc(), "a.txt", default);

        // Assert
        File.Exists(_fx.UserPath("a.txt")).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_Missing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFileAsync(_fx.Loc(), "a.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
