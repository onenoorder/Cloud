using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Tests;

public sealed class RateLimitTests
{
    private readonly TestTimeProvider _time = new();
    private readonly FixedWindowLoginRateLimiter _limiter;

    public RateLimitTests() => _limiter = new FixedWindowLoginRateLimiter(Options(2, 60), _time);

    private static IOptions<ApiOptions> Options(int attempts, int seconds) =>
        Microsoft.Extensions.Options.Options.Create(new ApiOptions { RateLimit = { LoginAttempts = attempts, WindowSeconds = seconds } });

    [Fact]
    public void TryAcquire_WithinLimit_ReturnsTrue()
    {
        // Arrange
        _limiter.TryAcquire("a");

        // Act
        bool allowed = _limiter.TryAcquire("a");

        // Assert
        allowed.Should().BeTrue();
    }

    [Fact]
    public void TryAcquire_OverLimit_ReturnsFalse()
    {
        // Arrange
        _limiter.TryAcquire("a");
        _limiter.TryAcquire("a");

        // Act
        bool allowed = _limiter.TryAcquire("a");

        // Assert
        allowed.Should().BeFalse();
    }

    [Fact]
    public void TryAcquire_OtherKey_IsIndependent()
    {
        // Arrange
        _limiter.TryAcquire("a");
        _limiter.TryAcquire("a");
        _limiter.TryAcquire("a");

        // Act
        bool allowed = _limiter.TryAcquire("b");

        // Assert
        allowed.Should().BeTrue();
    }

    [Fact]
    public void TryAcquire_AfterWindowExpired_StartsNewWindow()
    {
        // Arrange
        _limiter.TryAcquire("a");
        _limiter.TryAcquire("a");
        _limiter.TryAcquire("a");
        _time.Advance(TimeSpan.FromSeconds(61));

        // Act
        bool allowed = _limiter.TryAcquire("a");

        // Assert
        allowed.Should().BeTrue();
    }

    [Fact]
    public async Task UnaryServerHandler_LoginOverLimit_ThrowsResourceExhausted()
    {
        // Arrange
        ILoginRateLimiter limiter = Substitute.For<ILoginRateLimiter>();
        limiter.TryAcquire("1.1.1.1").Returns(false);
        LoginRateLimitInterceptor sut = new LoginRateLimitInterceptor(limiter, new ClientAddressResolver(), Microsoft.Extensions.Options.Options.Create(new ApiOptions()));
        Metadata headers = new Metadata { { "x-forwarded-for", "1.1.1.1" } };
        FakeServerCallContext context = FakeServerCallContext.Create(LoginRateLimitInterceptor.LoginMethod, headers);

        // Act
        Func<Task<string>> act = () => sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.ResourceExhausted);
    }

    [Fact]
    public async Task UnaryServerHandler_OtherMethod_SkipsLimiter()
    {
        // Arrange
        ILoginRateLimiter limiter = Substitute.For<ILoginRateLimiter>();
        LoginRateLimitInterceptor sut = new LoginRateLimitInterceptor(limiter, new ClientAddressResolver(), Microsoft.Extensions.Options.Options.Create(new ApiOptions()));
        FakeServerCallContext context = FakeServerCallContext.Create("/epiccloud.AuthService/Register");

        // Act
        string result = await sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        result.Should().Be("ok");
        limiter.DidNotReceiveWithAnyArgs().TryAcquire(default!);
    }

    [Fact]
    public async Task UnaryServerHandler_LoginWithinLimit_Continues()
    {
        // Arrange
        ILoginRateLimiter limiter = Substitute.For<ILoginRateLimiter>();
        limiter.TryAcquire(Arg.Any<string>()).Returns(true);
        LoginRateLimitInterceptor sut = new LoginRateLimitInterceptor(limiter, new ClientAddressResolver(), Microsoft.Extensions.Options.Options.Create(new ApiOptions()));
        DefaultHttpContext http = new DefaultHttpContext();
        FakeServerCallContext context = FakeServerCallContext.Create(LoginRateLimitInterceptor.LoginMethod, httpContext: http);

        // Act
        string result = await sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        result.Should().Be("ok");
    }

    [Fact]
    public void TryAcquire_ExplicitLimit_UsesThatLimitInsteadOfLoginAttempts()
    {
        // Arrange
        _limiter.TryAcquire("k", 5);
        _limiter.TryAcquire("k", 5);

        // Act
        bool third = _limiter.TryAcquire("k", 5);

        // Assert
        third.Should().BeTrue();
    }

    [Fact]
    public async Task UnaryServerHandler_AdminCallOverLimit_ThrowsResourceExhaustedWithAdminKey()
    {
        // Arrange
        ILoginRateLimiter limiter = Substitute.For<ILoginRateLimiter>();
        limiter.TryAcquire("admin:1.1.1.1", 60).Returns(false);
        LoginRateLimitInterceptor sut = new LoginRateLimitInterceptor(limiter, new ClientAddressResolver(), Microsoft.Extensions.Options.Options.Create(new ApiOptions()));
        Metadata headers = new Metadata { { "x-forwarded-for", "1.1.1.1" } };
        FakeServerCallContext context = FakeServerCallContext.Create("/epiccloud.AdminService/ListUsers", headers);

        // Act
        Func<Task<string>> act = () => sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.ResourceExhausted);
    }

    [Fact]
    public async Task UnaryServerHandler_AdminCallWithinLimit_Continues()
    {
        // Arrange
        ILoginRateLimiter limiter = Substitute.For<ILoginRateLimiter>();
        limiter.TryAcquire(Arg.Any<string>(), Arg.Any<int>()).Returns(true);
        LoginRateLimitInterceptor sut = new LoginRateLimitInterceptor(limiter, new ClientAddressResolver(), Microsoft.Extensions.Options.Options.Create(new ApiOptions()));
        FakeServerCallContext context = FakeServerCallContext.Create("/epiccloud.AdminService/DeleteUser", httpContext: new DefaultHttpContext());

        // Act
        string result = await sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        result.Should().Be("ok");
    }
}