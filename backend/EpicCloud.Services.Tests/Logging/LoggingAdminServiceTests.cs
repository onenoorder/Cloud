using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Logging;

public sealed class LoggingAdminServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly Guid TargetId = Guid.NewGuid();
    private readonly IAdminService inner = Substitute.For<IAdminService>();
    private readonly RecordingLogger recorder = new();
    private readonly LoggingAdminService sut;

    public LoggingAdminServiceTests() => sut = new LoggingAdminService(inner, new UseCaseLogger(recorder));

    public static TheoryData<string, Func<IAdminService, ICallerContext, Task>> UseCases => new()
    {
        { "AdminListUsers", (s, c) => s.ListUsersAsync(c, Ct) },
        { "AdminSetStorageAccess", (s, c) => s.SetStorageAccessAsync(c, new SetStorageAccessDto(TargetId, true), Ct) },
        { "AdminSetQuota", (s, c) => s.SetQuotaAsync(c, new SetQuotaDto(TargetId, 5), Ct) },
        { "AdminDeleteUser", (s, c) => s.DeleteUserAsync(c, TargetId, Ct) },
    };

    [Theory]
    [MemberData(nameof(UseCases))]
    public async Task UseCase_AdminCall_DelegatesAndAuditsAdminAndAction(string action, Func<IAdminService, ICallerContext, Task> call)
    {
        // Arrange
        TestCaller admin = TestCaller.Admin();

        // Act
        await call(sut, admin);

        // Assert
        inner.ReceivedCalls().Should().ContainSingle();
        recorder.Entries.Should().ContainSingle().Which.Properties.Should().Contain("Action", action).And.Contain("UserId", admin.UserId);
    }

    [Fact]
    public async Task DeleteUserAsync_InnerDenies_AuditsTargetAndFailure()
    {
        // Arrange
        inner.DeleteUserAsync(Arg.Any<ICallerContext>(), TargetId, Ct).Returns(Task.FromException(new PermissionDeniedException("no")));

        // Act
        Func<Task> act = () => sut.DeleteUserAsync(TestCaller.Admin(), TargetId, Ct);

        // Assert
        await act.Should().ThrowAsync<PermissionDeniedException>();
        recorder.Entries.Single().Properties.Should().Contain("ResourceId", TargetId).And.Contain("Result", "failure");
    }
}
