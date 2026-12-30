using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class ChunkAppenderTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;
    private readonly byte[] data = [1, 2, 3];

    private ChunkAppender Sut => new(context.Approval, context.Finder, context.ExpiryGuard, context.Storage, context.Sessions);

    [Fact]
    public async Task AppendAsync_ExpectedOffset_WritesChunkAndUpdatesSession()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b, context.Root);

        // Act
        UploadSession result = await Sut.AppendAsync(context.OwnerId, session.Id, 0, data, token);

        // Assert
        result.ReceivedBytes.Should().Be(3);
        await context.Storage.Received(1).WriteChunkAsync(session.Id, 0, Arg.Is<ReadOnlyMemory<byte>>(chunk => chunk.Length == 3), token);
        await context.Sessions.Received(1).UpdateAsync(session, token);
    }

    [Fact]
    public async Task AppendAsync_WrongOffset_ThrowsConflictWithoutWriting()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b, context.Root);

        // Act
        Func<Task> act = () => Sut.AppendAsync(context.OwnerId, session.Id, 5, data, token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        await context.Storage.DidNotReceiveWithAnyArgs().WriteChunkAsync(default, default, default, default);
    }

    [Fact]
    public async Task AppendAsync_ExpiredSession_ThrowsValidationAndDiscardsUpload()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.ExpiredAt(TestClock.Now), context.Root);

        // Act
        Func<Task> act = () => Sut.AppendAsync(context.OwnerId, session.Id, 0, data, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>().WithMessage("Upload session expired.");
        await context.Sessions.Received(1).DeleteAsync(context.OwnerId, session.Id, token);
        await context.Storage.Received(1).DiscardUploadAsync(session.Id, token);
    }

    [Fact]
    public async Task AppendAsync_UnknownSession_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => Sut.AppendAsync(context.OwnerId, Guid.NewGuid(), 0, data, token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task AppendAsync_UnapprovedUser_ThrowsPermissionDeniedWithoutWriting()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b, context.Root);
        context.AddUnapprovedUser();

        // Act
        Func<Task> act = () => Sut.AppendAsync(context.OwnerId, session.Id, 0, data, token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Storage.DidNotReceiveWithAnyArgs().WriteChunkAsync(default, default, default, default);
    }
}