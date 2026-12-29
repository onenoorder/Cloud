using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class DomainTransactionRunnerTests
{
    private readonly DomainTestContext context = new();
    private bool undone;

    [Fact]
    public async Task ExecuteAsync_WorkSucceeds_CommitsTransaction()
    {
        // Arrange

        // Act
        await context.Runner.ExecuteAsync(() => Task.CompletedTask, CancellationToken.None);

        // Assert
        await context.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_WorkFails_DoesNotCommitAndPropagates()
    {
        // Arrange
        StorageException failure = new StorageException("disk failed");

        // Act
        Func<Task> act = () => context.Runner.ExecuteAsync(() => Task.FromException(failure), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.Should().BeSameAs(failure);
        await context.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await context.Transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task ExecuteAsync_CommitFails_UndoesDiskStepAndRethrows()
    {
        // Arrange
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new StorageException("commit failed")));

        // Act
        Func<Task> act = () => context.Runner.ExecuteAsync(() => Task.CompletedTask, UndoAsync, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<StorageException>().WithMessage("commit failed");
        undone.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_CommitAndUndoFail_RethrowsTheCommitFailure()
    {
        // Arrange
        context.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new ConflictException("commit failed")));

        // Act
        Func<Task> act = () => context.Runner.ExecuteAsync(() => Task.CompletedTask, () => Task.FromException(new StorageException("undo failed")), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("commit failed");
    }

    [Fact]
    public async Task ExecuteAsync_WorkFails_DoesNotRunUndo()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Runner.ExecuteAsync(() => Task.FromException(new StorageException("x")), UndoAsync, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<StorageException>();
        undone.Should().BeFalse();
    }

    private Task UndoAsync()
    {
        undone = true;
        return Task.CompletedTask;
    }
}
