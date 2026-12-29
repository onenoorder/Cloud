using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class FolderSubtreeGuardTests
{
    private readonly DomainTestContext context = new();

    [Fact]
    public async Task EnsureMoveAllowedAsync_IntoItself_ThrowsValidation()
    {
        // Arrange
        Folder folder = context.AddFolder("A", context.Root);

        // Act
        Func<Task> act = () => context.SubtreeGuard.EnsureMoveAllowedAsync(folder, folder.Id, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task EnsureMoveAllowedAsync_IntoOwnDescendant_ThrowsValidation()
    {
        // Arrange
        Folder folder = context.AddFolder("A", context.Root);
        Folder descendant = context.AddFolder("B", context.AddFolder("C", folder));

        // Act
        Func<Task> act = () => context.SubtreeGuard.EnsureMoveAllowedAsync(folder, descendant.Id, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task EnsureMoveAllowedAsync_IntoSiblingBranch_DoesNotThrow()
    {
        // Arrange
        Folder folder = context.AddFolder("A", context.Root);
        Folder target = context.AddFolder("B", context.Root);

        // Act
        Func<Task> act = () => context.SubtreeGuard.EnsureMoveAllowedAsync(folder, target.Id, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task EnsureMoveAllowedAsync_UnknownTarget_ThrowsNotFound()
    {
        // Arrange
        Folder folder = context.AddFolder("A", context.Root);

        // Act
        Func<Task> act = () => context.SubtreeGuard.EnsureMoveAllowedAsync(folder, Guid.NewGuid(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
