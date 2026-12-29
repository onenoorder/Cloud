using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class SafePathResolverTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("../x")]
    [InlineData("a/../../b")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("/etc/passwd")]
    [InlineData("\\windows")]
    [InlineData("C:\\Windows")]
    [InlineData("C:")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("trailingdot.")]
    [InlineData("trailingspace ")]
    [InlineData("nul\0char")]
    public void Resolve_UnsafeName_ThrowsValidationException(string name)
    {
        // Arrange
        SafePathResolver resolver = _fx.Resolver;

        // Act
        Func<string> act = () => resolver.Resolve(_fx.UserId, [name]);

        // Assert
        act.Should().Throw<ValidationException>().WithMessage("invalid path");
    }

    [Fact]
    public void Resolve_TooLongName_ThrowsValidationException()
    {
        // Arrange
        string name = new string('a', 256);

        // Act
        Func<string> act = () => _fx.Resolver.Resolve(_fx.UserId, [name]);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Resolve_NullName_ThrowsValidationException()
    {
        // Arrange
        string[] names = [null!];

        // Act
        Func<string> act = () => _fx.Resolver.Resolve(_fx.UserId, names);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Resolve_PercentEncodedDots_StaysLiteralSafeName()
    {
        // Arrange
        string expected = _fx.UserPath("%2e%2e", "file.txt");

        // Act
        string path = _fx.Resolver.Resolve(_fx.UserId, ["%2e%2e", "file.txt"]);

        // Assert
        path.Should().Be(expected);
    }

    [Fact]
    public void Resolve_NoNames_ReturnsUserRoot()
    {
        // Arrange
        string expected = _fx.UserRoot;

        // Act
        string path = _fx.Resolver.Resolve(_fx.UserId, []);

        // Assert
        path.Should().Be(expected);
    }

    [Fact]
    public void Resolve_EmptyUserId_ThrowsValidationException()
    {
        // Arrange
        Guid empty = Guid.Empty;

        // Act
        Func<string> act = () => _fx.Resolver.Resolve(empty, ["a"]);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void PartPath_EmptySessionId_ThrowsValidationException()
    {
        // Arrange
        Guid empty = Guid.Empty;

        // Act
        Func<string> act = () => _fx.Resolver.PartPath(empty);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void PartPath_ValidSessionId_IsInsideUploadsDirectory()
    {
        // Arrange
        Guid sessionId = Guid.NewGuid();

        // Act
        string path = _fx.Resolver.PartPath(sessionId);

        // Assert
        path.Should().Be(Path.Combine(_fx.Root, ".uploads", sessionId + ".part"));
    }

    [Fact]
    public void ResolveSibling_ValidName_ReplacesLastSegment()
    {
        // Arrange
        StorageLocation location = _fx.Loc("a", "b");

        // Act
        string path = _fx.Resolver.ResolveSibling(location, "c");

        // Assert
        path.Should().Be(_fx.UserPath("a", "c"));
    }

    [Fact]
    public void ResolveParent_NestedLocation_ReturnsParent()
    {
        // Arrange
        StorageLocation location = _fx.Loc("a", "b");

        // Act
        string path = _fx.Resolver.ResolveParent(location);

        // Assert
        path.Should().Be(_fx.UserPath("a"));
    }

    [Fact]
    public void RootPath_Configured_IsFullPathWithoutTrailingSeparator()
    {
        // Arrange
        string expected = _fx.Root;

        // Act
        string root = _fx.Resolver.RootPath;

        // Assert
        root.Should().Be(expected);
    }

    [SymlinkFact]
    public void Resolve_FolderIsSymlink_ThrowsValidationException()
    {
        // Arrange
        string outside = Directory.CreateDirectory(Path.Combine(_fx.Root, "outside")).FullName;
        _fx.WithUserRoot();
        Directory.CreateSymbolicLink(_fx.UserPath("link"), outside);

        // Act
        Func<string> act = () => _fx.Resolver.Resolve(_fx.UserId, ["link", "x"]);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [SymlinkFact]
    public void PartPath_UploadsIsSymlink_ThrowsValidationException()
    {
        // Arrange
        string outside = Directory.CreateDirectory(Path.Combine(_fx.Root, "outside")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(_fx.Root, ".uploads"), outside);

        // Act
        Func<string> act = () => _fx.Resolver.PartPath(Guid.NewGuid());

        // Assert
        act.Should().Throw<ValidationException>();
    }
}
