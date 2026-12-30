using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Files;

public class UploadCompleterTests
{
    private readonly DomainTestContext context = new();
    private readonly CancellationToken token = CancellationToken.None;

    private UploadCompleter Sut => new(context.Approval, context.Finder, context.ExpiryGuard, context.Verifier, context.Names, context.Committer);

    [Fact]
    public async Task CompleteAsync_CompleteUploadWithMatchingHash_StoresFileCommitsDiskAndTransaction()
    {
        // Arrange
        Folder docs = context.AddFolder("Docs", context.Root);
        UploadSession session = context.AddSession(b => b.Complete(), docs);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);

        // Act
        FileItem result = await Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        result.Should().BeEquivalentTo(new { FolderId = docs.Id, Hash = TestHashes.Valid, ModifiedAt = TestClock.Now });
        await context.Files.Received(1).AddAsync(result, token);
        await context.Sessions.Received(1).DeleteAsync(context.OwnerId, session.Id, token);
        await context.Storage.Received(1).CommitFileAsync(session.Id, context.MatchLocation("Docs"), "upload.bin", token);
        await context.Transaction.Received(1).CommitAsync(token);
    }

    [Fact]
    public async Task CompleteAsync_IncompleteUpload_ThrowsValidationAndKeepsSession()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Received(3), context.Root);

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Sessions.DidNotReceiveWithAnyArgs().DeleteAsync(default, default, default);
    }

    [Fact]
    public async Task CompleteAsync_HashMismatch_ThrowsValidationAndDiscardsUpload()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Other.Hex);

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Storage.Received(1).DiscardUploadAsync(session.Id, token);
        await context.Storage.DidNotReceiveWithAnyArgs().CommitFileAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task CompleteAsync_ExpiredSession_ThrowsValidationAndDiscardsUpload()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete().ExpiredAt(TestClock.Now), context.Root);

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        await context.Storage.Received(1).DiscardUploadAsync(session.Id, token);
    }

    [Fact]
    public async Task CompleteAsync_NameTakenMeanwhile_ThrowsConflict()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);
        context.Files.IsNameTakenAsync(context.OwnerId, context.Root.Id, Arg.Any<ItemName>(), null, token).Returns(true);

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CompleteAsync_TargetFolderGone_ThrowsNotFound()
    {
        // Arrange
        Folder missingFolder = Folder.CreateChild(context.OwnerId, context.Root.Id, ItemName.Create("Gone"));
        UploadSession session = context.AddSession(b => b.Complete(), missingFolder);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CompleteAsync_DiskCommitFails_DoesNotCommitTransaction()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);
        context.Storage.CommitFileAsync(session.Id, Arg.Any<StorageLocation>(), Arg.Any<string>(), token).Returns(Task.FromException(new StorageException("disk")));

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CompleteAsync_TransactionCommitFails_DeletesCommittedFile()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.Storage.ComputeUploadHashAsync(session.Id, token).Returns(TestHashes.Valid.Hex);
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit")));

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        await context.Storage.Received(1).DeleteFileAsync(context.MatchLocation(), "upload.bin", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CompleteAsync_UnapprovedUser_ThrowsPermissionDeniedWithoutCommit()
    {
        // Arrange
        UploadSession session = context.AddSession(b => b.Complete(), context.Root);
        context.AddUnapprovedUser();

        // Act
        Func<Task> act = () => Sut.CompleteAsync(context.OwnerId, session.Id, TestHashes.Valid, token);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        await context.Storage.DidNotReceiveWithAnyArgs().CommitFileAsync(default, default!, default!, default);
    }
}