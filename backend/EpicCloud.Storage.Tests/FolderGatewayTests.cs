using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class FolderGatewayTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task CreateUserRootAsync_NewUser_CreatesDirectoryAndIsIdempotent()
    {
        // Arrange
        await _fx.Gateway.CreateUserRootAsync(_fx.UserId, default);

        // Act
        await _fx.Gateway.CreateUserRootAsync(_fx.UserId, default);

        // Assert
        Directory.Exists(_fx.UserRoot).Should().BeTrue();
    }

    [Fact]
    public async Task CreateFolderAsync_ParentExists_CreatesRealNamedDirectory()
    {
        // Arrange
        _fx.WithFolder("Photos");

        // Act
        await _fx.Gateway.CreateFolderAsync(_fx.Loc("Photos", "Summer 2024"), default);

        // Assert
        Directory.Exists(_fx.UserPath("Photos", "Summer 2024")).Should().BeTrue();
    }

    [Fact]
    public async Task CreateFolderAsync_AlreadyExists_ThrowsConflict()
    {
        // Arrange
        _fx.WithFolder("Photos");

        // Act
        Func<Task> act = () => _fx.Gateway.CreateFolderAsync(_fx.Loc("Photos"), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreateFolderAsync_ParentMissing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CreateFolderAsync(_fx.Loc("missing", "child"), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateFolderAsync_RootLocation_ThrowsValidation()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CreateFolderAsync(_fx.Loc(), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../x")]
    [InlineData("a/../../b")]
    [InlineData("/abs")]
    [InlineData("C:\\x")]
    public async Task CreateFolderAsync_TraversalName_ThrowsValidationAndCreatesNothing(string name)
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CreateFolderAsync(_fx.Loc(name), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        Directory.GetDirectories(_fx.Root).Should().ContainSingle();
    }

    [Fact]
    public async Task RenameFolderAsync_Valid_RenamesWithContent()
    {
        // Arrange
        _fx.WithFile("data", "Old", "a.txt");

        // Act
        await _fx.Gateway.RenameFolderAsync(_fx.Loc("Old"), "New", default);

        // Assert
        File.ReadAllText(_fx.UserPath("New", "a.txt")).Should().Be("data");
        Directory.Exists(_fx.UserPath("Old")).Should().BeFalse();
    }

    [Fact]
    public async Task RenameFolderAsync_TargetExists_ThrowsConflict()
    {
        // Arrange
        _fx.WithFolder("A").WithFolder("B");

        // Act
        Func<Task> act = () => _fx.Gateway.RenameFolderAsync(_fx.Loc("A"), "B", default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RenameFolderAsync_SourceMissing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.RenameFolderAsync(_fx.Loc("A"), "B", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData("..")]
    [InlineData("x/y")]
    public async Task RenameFolderAsync_UnsafeNewName_ThrowsValidation(string newName)
    {
        // Arrange
        _fx.WithFolder("A");

        // Act
        Func<Task> act = () => _fx.Gateway.RenameFolderAsync(_fx.Loc("A"), newName, default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task MoveFolderAsync_Valid_MovesSubtree()
    {
        // Arrange
        _fx.WithFile("x", "A", "f.txt").WithFolder("B");

        // Act
        await _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.Loc("B"), default);

        // Assert
        File.ReadAllText(_fx.UserPath("B", "A", "f.txt")).Should().Be("x");
    }

    [Theory]
    [InlineData("A")]
    [InlineData("A/C")]
    public async Task MoveFolderAsync_IntoOwnSubtree_ThrowsValidation(string target)
    {
        // Arrange
        _fx.WithFolder("A", "C");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.Loc(target.Split('/')), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task MoveFolderAsync_SiblingWithSamePrefix_IsAllowed()
    {
        // Arrange
        _fx.WithFolder("A").WithFolder("A2");

        // Act
        await _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.Loc("A2"), default);

        // Assert
        Directory.Exists(_fx.UserPath("A2", "A")).Should().BeTrue();
    }

    [Fact]
    public async Task MoveFolderAsync_TargetNameExists_ThrowsConflict()
    {
        // Arrange
        _fx.WithFolder("A").WithFolder("B", "A");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.Loc("B"), default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task MoveFolderAsync_TargetParentMissing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithFolder("A");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.Loc("Nope"), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task MoveFolderAsync_OtherOwnerTarget_ThrowsValidation()
    {
        // Arrange
        _fx.WithFolder("A");

        // Act
        Func<Task> act = () => _fx.Gateway.MoveFolderAsync(_fx.Loc("A"), _fx.LocOf(Guid.NewGuid()), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task DeleteFolderAsync_WithContent_RemovesRecursively()
    {
        // Arrange
        _fx.WithFile("x", "A", "B", "f.txt");

        // Act
        await _fx.Gateway.DeleteFolderAsync(_fx.Loc("A"), default);

        // Assert
        Directory.Exists(_fx.UserPath("A")).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFolderAsync_Missing_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFolderAsync(_fx.Loc("A"), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteFolderAsync_UserRoot_ThrowsValidation()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFolderAsync(_fx.Loc(), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        Directory.Exists(_fx.UserRoot).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteFolderAsync_OtherUsersFolderName_ThrowsNotFoundAndKeepsData()
    {
        // Arrange
        StorageFixture owner = _fx.WithFile("secret", "Private", "s.txt");
        Guid other = Guid.NewGuid();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFolderAsync(_fx.LocOf(other, "Private"), default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        File.Exists(owner.UserPath("Private", "s.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteFolderAsync_OtherUserTraversesIntoOwner_ThrowsValidationAndKeepsData()
    {
        // Arrange
        StorageFixture owner = _fx.WithFile("secret", "s.txt");
        Guid other = Guid.NewGuid();

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFolderAsync(_fx.LocOf(other, "..", _fx.UserId.ToString()), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        File.Exists(owner.UserPath("s.txt")).Should().BeTrue();
    }

    [SymlinkFact]
    public async Task DeleteFolderAsync_PathThroughSymlink_ThrowsValidationAndKeepsTarget()
    {
        // Arrange
        string outside = Directory.CreateDirectory(Path.Combine(_fx.Root, "outside", "victim")).FullName;
        _fx.WithUserRoot();
        Directory.CreateSymbolicLink(_fx.UserPath("link"), Path.GetDirectoryName(outside)!);

        // Act
        Func<Task> act = () => _fx.Gateway.DeleteFolderAsync(_fx.Loc("link", "victim"), default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        Directory.Exists(outside).Should().BeTrue();
    }
}
