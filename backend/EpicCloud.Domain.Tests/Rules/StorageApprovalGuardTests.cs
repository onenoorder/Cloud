using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class StorageApprovalGuardTests
{
    private readonly DomainTestContext context = new();

    [Fact]
    public async Task EnsureAsync_ApprovedUser_DoesNotThrow()
    {
        // Arrange
        context.AddUser(10);

        // Act
        Func<Task> act = () => context.Approval.EnsureAsync(context.OwnerId, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task EnsureAsync_UnapprovedUser_ThrowsPermissionDenied()
    {
        // Arrange
        context.AddUnapprovedUser();

        // Act
        Func<Task> act = () => context.Approval.EnsureAsync(context.OwnerId, CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<PermissionDeniedException>()).Which.ErrorCode.Should().Be(PermissionDeniedException.StorageNotApprovedCode);
    }

    [Fact]
    public async Task EnsureAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange

        // Act
        Func<Task> act = () => context.Approval.EnsureAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
