using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage.Tests;

public sealed class UploadGatewayTests : IDisposable
{
    private static readonly byte[] Hello = "hello"u8.ToArray();

    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task WriteChunkAsync_OffsetZero_CreatesPartFile()
    {
        // Arrange
        Guid session = Guid.NewGuid();

        // Act
        await _fx.Gateway.WriteChunkAsync(session, 0, Hello, default);

        // Assert
        File.ReadAllBytes(_fx.PartPath(session)).Should().Equal(Hello);
    }

    [Fact]
    public async Task WriteChunkAsync_OffsetEqualsLength_Appends()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        await _fx.Gateway.WriteChunkAsync(session, 0, Hello, default);

        // Act
        await _fx.Gateway.WriteChunkAsync(session, 5, "world"u8.ToArray(), default);

        // Assert
        File.ReadAllText(_fx.PartPath(session)).Should().Be("helloworld");
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(0)]
    public async Task WriteChunkAsync_OffsetMismatch_ThrowsConflictAndKeepsPart(long offset)
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "hello");

        // Act
        Func<Task> act = () => _fx.Gateway.WriteChunkAsync(session, offset, Hello, default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        File.ReadAllText(_fx.PartPath(session)).Should().Be("hello");
    }

    [Fact]
    public async Task WriteChunkAsync_NewPartWithNonZeroOffset_ThrowsConflict()
    {
        // Arrange
        Guid session = Guid.NewGuid();

        // Act
        Func<Task> act = () => _fx.Gateway.WriteChunkAsync(session, 1, Hello, default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task WriteChunkAsync_EmptySession_ThrowsValidation()
    {
        // Arrange
        Guid session = Guid.Empty;

        // Act
        Func<Task> act = () => _fx.Gateway.WriteChunkAsync(session, 0, Hello, default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ComputeUploadHashAsync_KnownContent_ReturnsLowercaseSha3Hex()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "abc");

        // Act
        string hash = await _fx.Gateway.ComputeUploadHashAsync(session, default);

        // Assert
        hash.Should().Be("3a985da74fe225b2045c172d6bd390bd855f086e3e9d525b46bfe24511431532");
    }

    [Fact]
    public async Task ComputeUploadHashAsync_MissingPart_ThrowsNotFound()
    {
        // Arrange
        Guid session = Guid.NewGuid();

        // Act
        Func<Task<string>> act = () => _fx.Gateway.ComputeUploadHashAsync(session, default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CommitFileAsync_Valid_MovesPartToRealName()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "payload").WithFolder("Docs");

        // Act
        await _fx.Gateway.CommitFileAsync(session, _fx.Loc("Docs"), "Report final.pdf", default);

        // Assert
        File.ReadAllText(_fx.UserPath("Docs", "Report final.pdf")).Should().Be("payload");
        File.Exists(_fx.PartPath(session)).Should().BeFalse();
    }

    [Fact]
    public async Task CommitFileAsync_TargetExists_ThrowsConflictAndKeepsExistingAndPart()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "new").WithFile("old", "a.txt");

        // Act
        Func<Task> act = () => _fx.Gateway.CommitFileAsync(session, _fx.Loc(), "a.txt", default);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        File.ReadAllText(_fx.UserPath("a.txt")).Should().Be("old");
        File.Exists(_fx.PartPath(session)).Should().BeTrue();
    }

    [Fact]
    public async Task CommitFileAsync_FolderMissing_ThrowsNotFound()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "x").WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CommitFileAsync(session, _fx.Loc("Nope"), "a.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CommitFileAsync_MissingPart_ThrowsNotFound()
    {
        // Arrange
        _fx.WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CommitFileAsync(Guid.NewGuid(), _fx.Loc(), "a.txt", default);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData("../a.txt")]
    [InlineData("..")]
    public async Task CommitFileAsync_TraversalFileName_ThrowsValidationAndKeepsPart(string name)
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "x").WithUserRoot();

        // Act
        Func<Task> act = () => _fx.Gateway.CommitFileAsync(session, _fx.Loc(), name, default);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        File.Exists(_fx.PartPath(session)).Should().BeTrue();
    }

    [Fact]
    public async Task DiscardUploadAsync_ExistingPart_DeletesIt()
    {
        // Arrange
        Guid session = Guid.NewGuid();
        _fx.WithPart(session, "x");

        // Act
        await _fx.Gateway.DiscardUploadAsync(session, default);

        // Assert
        File.Exists(_fx.PartPath(session)).Should().BeFalse();
    }

    [Fact]
    public async Task DiscardUploadAsync_MissingPart_DoesNotThrow()
    {
        // Arrange
        Guid session = Guid.NewGuid();

        // Act
        Func<Task> act = () => _fx.Gateway.DiscardUploadAsync(session, default);

        // Assert
        await act.Should().NotThrowAsync();
    }
}
