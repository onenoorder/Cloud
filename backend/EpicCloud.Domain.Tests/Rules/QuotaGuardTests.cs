using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Rules;

public class QuotaGuardTests
{
    private readonly DomainTestContext context = new();

    [Theory]
    [InlineData(40, 60)]
    [InlineData(0, 100)]
    public async Task EnsureWithinQuotaAsync_FitsInQuota_DoesNotThrow(long used, long requested)
    {
        // Arrange
        context.AddUser(100);
        context.Files.SumSizeAsync(context.OwnerId, Arg.Any<CancellationToken>()).Returns(used);

        // Act
        Func<Task> act = () => context.Quota.EnsureWithinQuotaAsync(context.OwnerId, FileSize.Create(requested), CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task EnsureWithinQuotaAsync_ExceedsQuota_ThrowsQuotaExceeded()
    {
        // Arrange
        context.AddUser(100);
        context.Files.SumSizeAsync(context.OwnerId, Arg.Any<CancellationToken>()).Returns(41);

        // Act
        Func<Task> act = () => context.Quota.EnsureWithinQuotaAsync(context.OwnerId, FileSize.Create(60), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<QuotaExceededException>();
    }

    [Fact]
    public async Task EnsureWithinQuotaAsync_UnknownUser_ThrowsNotFound()
    {
        // Arrange
        context.Users.FindByIdAsync(context.OwnerId, Arg.Any<CancellationToken>()).Returns((User?)null);

        // Act
        Func<Task> act = () => context.Quota.EnsureWithinQuotaAsync(context.OwnerId, FileSize.Create(1), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
