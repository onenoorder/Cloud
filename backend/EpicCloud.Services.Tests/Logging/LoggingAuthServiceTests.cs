using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Logging;

public sealed class LoggingAuthServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IAuthService inner = Substitute.For<IAuthService>();
    private readonly RecordingLogger recorder = new();
    private readonly LoggingAuthService sut;

    public LoggingAuthServiceTests() => sut = new LoggingAuthService(inner, new UseCaseLogger(recorder));

    public static TheoryData<string, Func<IAuthService, Task>> UseCases => new()
    {
        { "Register", s => s.RegisterAsync(new RegisterDto("alice", "s3cret-password"), Ct) },
        { "Login", s => s.LoginAsync(TestCaller.Anonymous(), new LoginDto("alice", "s3cret-password", "ip"), Ct) },
        { "RefreshToken", s => s.RefreshTokenAsync(TestCaller.Anonymous(), new RefreshTokenDto("secret-refresh"), Ct) },
        { "Logout", s => s.LogoutAsync(new LogoutDto("secret-refresh"), Ct) },
        { "GetCurrentUser", s => s.GetCurrentUserAsync(TestCaller.Authenticated(), Ct) },
        { "ChangePassword", s => s.ChangePasswordAsync(TestCaller.Authenticated(), new ChangePasswordDto("s3cret-password", "s3cret-new"), Ct) },
    };

    [Theory]
    [MemberData(nameof(UseCases))]
    public async Task UseCase_AnyCall_DelegatesAndLogsActionWithoutSecrets(string action, Func<IAuthService, Task> call)
    {
        // Arrange
        inner.ReceivedCalls().Should().BeEmpty();

        // Act
        await call(sut);

        // Assert
        inner.ReceivedCalls().Should().ContainSingle();
        LogEntry entry = recorder.Entries.Should().ContainSingle().Which;
        entry.Properties.Should().Contain("Action", action);
        entry.Message.Should().NotContainAny("s3cret", "secret-refresh", "alice");
    }

    [Fact]
    public async Task LoginAsync_InnerThrowsUnauthenticated_LogsFailureWithoutUserName()
    {
        // Arrange
        inner.LoginAsync(Arg.Any<ICallerContext>(), Arg.Any<LoginDto>(), Ct).Returns<AuthResultDto>(_ => throw new UnauthenticatedException("invalid credentials"));

        // Act
        Func<Task<AuthResultDto>> act = () => sut.LoginAsync(TestCaller.Anonymous(), new LoginDto("alice", "s3cret-password", "ip"), Ct);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        recorder.Entries.Single().Message.Should().Contain("unauthenticated").And.NotContain("alice");
    }
}
