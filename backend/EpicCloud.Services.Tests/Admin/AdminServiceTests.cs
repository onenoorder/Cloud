using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Admin;

public sealed class AdminServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IAdminAccessGuard access = Substitute.For<IAdminAccessGuard>();
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly AdminService sut;
    private readonly TestCaller admin = TestCaller.Admin();

    public AdminServiceTests() => sut = new AdminService(access, users);

    public static TheoryData<Func<IAdminService, ICallerContext, Task>> AllUseCases => new()
    {
        (s, c) => s.ListUsersAsync(c, Ct),
        (s, c) => s.SetStorageAccessAsync(c, new SetStorageAccessDto(Guid.NewGuid(), true), Ct),
        (s, c) => s.SetQuotaAsync(c, new SetQuotaDto(Guid.NewGuid(), 5), Ct),
        (s, c) => s.DeleteUserAsync(c, Guid.NewGuid(), Ct),
    };

    [Theory]
    [MemberData(nameof(AllUseCases))]
    public async Task UseCase_AccessDenied_ThrowsWithoutTouchingRepository(Func<IAdminService, ICallerContext, Task> useCase)
    {
        // Arrange
        access.EnsureAsync(admin, Ct).Returns(Task.FromException(new PermissionDeniedException("no")));

        // Act
        Func<Task> act = () => useCase(sut, admin);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        users.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task ListUsersAsync_AuthorizedAdmin_ReturnsSummaries()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.ListAsync(Ct).Returns([new UserUsage(user, 123)]);

        // Act
        IReadOnlyList<UserSummaryDto> result = await sut.ListUsersAsync(admin, Ct);

        // Assert
        result.Should().Equal(new UserSummaryDto(user.Id, "alice", true, 123, 1024, FixedClock.Default));
    }

    [Fact]
    public async Task SetStorageAccessAsync_AuthorizedAdmin_ReturnsUpdatedSummary()
    {
        // Arrange
        User user = new UserBuilder().Unapproved().Build();
        users.SetStorageAccessAsync(user.Id, false, Ct).Returns(new UserUsage(user, 5));

        // Act
        UserSummaryDto result = await sut.SetStorageAccessAsync(admin, new SetStorageAccessDto(user.Id, false), Ct);

        // Assert
        result.Should().Be(new UserSummaryDto(user.Id, "alice", false, 5, 1024, FixedClock.Default));
    }

    [Fact]
    public async Task SetQuotaAsync_AuthorizedAdmin_ReturnsUpdatedSummary()
    {
        // Arrange
        User user = new UserBuilder().Build();
        users.SetQuotaAsync(user.Id, 2048, Ct).Returns(new UserUsage(user, 5));

        // Act
        UserSummaryDto result = await sut.SetQuotaAsync(admin, new SetQuotaDto(user.Id, 2048), Ct);

        // Assert
        await users.Received(1).SetQuotaAsync(user.Id, 2048, Ct);
        result.UserName.Should().Be("alice");
    }

    [Fact]
    public async Task DeleteUserAsync_AuthorizedAdmin_DeletesUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        await sut.DeleteUserAsync(admin, userId, Ct);

        // Assert
        await users.Received(1).DeleteAsync(userId, Ct);
    }
}
